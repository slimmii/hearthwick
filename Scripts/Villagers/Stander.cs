// Someone who stands in one place and can be talked to (Nerissa by the sea, the traders at their wagons): a character
// with a name over their head and a speech bubble, who turns to whoever is near. They are the same in every game and
// only talk to the player of this one, so nothing is sent.
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;

namespace Hearthwick.Villagers
{
    public abstract partial class Stander : Node3D, IInteractable
    {
        public CharacterRig Rig { get; private set; }
        /// <summary>Their parts, made before (CharacterRig.Bake); null: built when they are put in the world.</summary>
        public System.Collections.Generic.Dictionary<string, MeshBuilder> Baked;
        /// <summary>The way they look with nobody about.</summary>
        public float Rest;
        /// <summary>Do they turn to whoever comes near (not while they are busy with something)?</summary>
        public bool Heed = true;
        SpeechBubble bubble;
        float yaw, waveT, bubbleT;
        public bool Speaking => bubbleT > 0f;
        public string Saying => Speaking ? bubble.Text : null;

        protected abstract Appearance Looks { get; }
        /// <summary>What they are called, and what stands over their head.</summary>
        public abstract string Called { get; }
        protected virtual string Over => Called;

        public override void _Ready()
        {
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            if (Baked != null) Rig.Build(Looks, Baked); else Rig.Build(Looks);
            Baked = null;
            yaw = Rest;
            Rig.Rotation = new Vector3(0, yaw, 0);
            bubble = new SpeechBubble { Position = new Vector3(0, 1.96f, 0) };
            AddChild(bubble);
            AddChild(new Label3D
            {
                Text = Over, Position = new Vector3(0, 1.78f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f, FontSize = 32,
                OutlineSize = 8, Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 9f,
            });
        }

        /// <summary>Says a line (its English template and what goes into it) for as long as it takes to read.</summary>
        public void Say(string template, params string[] args)
        {
            var line = SpokenLine.Unpack(SpokenLine.Pack(null, template, args));
            bubble.Say(Called, line.Shown);
            bubbleT = SpeechBubble.ReadTime(line.Shown);
            Events.Emit(Events.Spoke, new Speech(this, Called, line.English) { Shown = line.Shown, ToYou = true });
        }

        public void Hush() { bubbleT = 0f; if (bubble != null) bubble.Hush(); }

        public void Wave() { Rig.Pose = RigPose.Wave; waveT = 1.4f; }

        /// <summary>What they said goes again after a while (a part of Step, for who is moved about by something else).</summary>
        public void Voice(float dt) { if (bubbleT > 0f && (bubbleT -= dt) <= 0f) bubble.Hush(); }

        public void Step(float dt, GameWorld w)
        {
            Voice(dt);
            if (waveT > 0f && (waveT -= dt) <= 0f) Rig.Pose = RigPose.Normal;
            // (whoever is talking to them first, else whoever is nearest)
            Vector3 at = Speaking ? w.Player.GlobalPosition : SharedWorld.Nearest(w.Player, GlobalPosition, out _).Ground;
            var to = at - GlobalPosition;
            to.Y = 0f;
            float want = Heed && to.Length() < (Speaking ? 14f : 7f) && to.Length() > 0.2f ? Mathf.Atan2(-to.X, -to.Z) : Rest;
            yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-dt * 4f));
            Rig.Rotation = new Vector3(0, yaw, 0);
        }

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up;
        public virtual float InteractRadius => 2.5f;
        public virtual string InteractPrompt => Loc.F("Talk to {0}", Called);
        public string InteractTitle => Called;
        public virtual string InteractVerb => Loc.T("Talk");
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 2.02f;
        public virtual bool CanInteract(PlayerCharacter p) => p.Riding == null;
        public abstract void Interact(PlayerCharacter p);
    }
}
