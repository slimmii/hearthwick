// Emberhold's gate. One knocks (E): three blows go round the halls, horns answer from the depths, somebody calls out, the
// lock's wheel turns, the bolts go home and the two leaves of bronze slide away into the wall. It stays open while anybody is
// near it, and shuts by itself when they are gone; from within it opens for whoever comes up the passage.
//
// Whether it is open is the world's, the same for every player: the authority says so (requests `hold_knock`; events
// `hold_knock`, `hold_gate`), each game turns the wheel and moves the leaves itself. Nothing of it is saved: a world begins with
// its gate shut. In a world whose mountain has no room for the halls (HallsPlan.Get is null) it never opens, as before.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Dwarves
{
    public sealed partial class HoldGate : Node3D, IInteractable
    {
        public const string Voice = "a voice behind the gate";
        /// <summary>How long after the first blow the answer comes, and after that the wheel begins to turn; how long the wheel
        /// takes, and the leaves.</summary>
        const float AnswerAfter = 2.1f, WheelAfter = 0.9f, WheelTime = 1.7f, SlideTime = 5.2f;
        const float Turning = WheelTime + SlideTime;
        /// <summary>It stays open while somebody is this near its threshold (metres), and so long after.</summary>
        const float Stay = 32f, StayFor = 14f, FromWithin = 13f;

        static readonly string[] Shut =
        {
            Loc.N("We're not open yet! Come back another day."),
            Loc.N("Still not open. The hinges want another hundred years of oil. Well, weeks."),
            Loc.N("We heard you. The whole mountain heard you. Not yet!"),
        };
        static readonly string[] Welcome =
        {
            Loc.N("A guest! Sound the horns! Stand clear of the leaves!"),
            Loc.N("We heard you. The whole mountain heard you. Come in!"),
            Loc.N("Open up, there's somebody at the door! No, the big one!"),
            Loc.N("Come in, come in. Wipe your feet, it's polished granite."),
            Loc.N("Visitors! Somebody tell the kitchen!"),
        };

        /// <summary>There is something behind it: it opens to whoever knocks.</summary>
        public bool Opens { get; init; }
        /// <summary>Is it open, or going open? And how far along it is: 0 shut .. 1 open (the wheel, then the leaves).</summary>
        public bool Open { get; private set; }
        public float Along { get; private set; }
        /// <summary>Is there anything to be seen through it?</summary>
        public bool Ajar => Along * Turning > WheelTime + 0.02f;
        public string State => Along <= 0f ? "shut" : Along >= 1f ? "open" : Open ? "opening" : "shutting";
        /// <summary>What lies behind can be walked on (HallsFeature): the leaves wait for it.</summary>
        public Func<bool> Ready;

        Label3D bubble;
        AudioStreamPlayer3D sound, moving;
        float bubbleT, answerIn = -1f, openIn = -1f, lonely;
        int knocks;
        readonly HashSet<int> known = new();
        readonly (Node3D Leaf, Node3D Wheel)[] leaves = new (Node3D, Node3D)[2];
        static Task<AudioStreamWav> knock, horns, turning;
        static AudioStreamWav Knocking => SeaSound.Get(ref knock, HoldSounds.RenderKnock);
        static AudioStreamWav Horns => SeaSound.Get(ref horns, HoldSounds.RenderHorns);
        static AudioStreamWav Grinding => SeaSound.Get(ref turning, () => HoldSounds.RenderGate(WheelTime, SlideTime));

        public string Saying => bubbleT > 0f ? bubble.Text : null;
        public int Knocks => knocks;

        public override void _Ready()
        {
            bubble = new Label3D
            {
                Position = new Vector3(0f, 3.1f, HoldMeshes.DoorZ - 0.9f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40, OutlineSize = 14,
                Modulate = Palette.Hex("#4a2f20"), OutlineModulate = Palette.Hex("#fff8ea"), Visible = false, Width = 720,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Bottom, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            AudioStreamPlayer3D Player3D(string name, float unit) => new() { Name = name, UnitSize = unit, MaxDistance = 180f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = new Vector3(0f, 1.5f, HoldMeshes.DoorZ) };
            AddChild(sound = Player3D("Knock", 14f));
            AddChild(moving = Player3D("Turning", 16f));
            SharedWorld.On("hold_knock", (who, _) => Knock());
            SharedWorld.OnEvent("hold_knock", d => { knocks = int.TryParse(d, out int n) ? n : knocks; Sound(); });
            SharedWorld.OnEvent("hold_gate", d => Set(d == "1"));
        }

        /// <summary>Hangs the leaves: put makes a mesh a child of a node of the castle's.</summary>
        public void Hang(Func<Node3D, string, Mesh, MeshInstance3D> put)
        {
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                var leaf = new Node3D { Name = s < 0 ? "LeafR" : "LeafL" };
                AddChild(leaf);
                put(leaf, "Bronze", HoldMeshes.Make(b => HoldMeshes.GateLeaf(b, s)));
                // (the wheel turns about its own middle)
                var wheel = new Node3D { Name = "Wheel", Position = new Vector3(0f, HoldMeshes.WheelY, 0f) };
                leaf.AddChild(wheel);
                put(wheel, "Half", HoldMeshes.Make(b => { using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(0f, -HoldMeshes.WheelY, 0f)))) HoldMeshes.GateWheel(b, s); }));
                float half = HoldMeshes.LeafAway;
                var body = new AnimatableBody3D { Name = "Body", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0, SyncToPhysics = false };
                body.AddChild(new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(half, HoldMeshes.LeafHigh, HoldMeshes.LeafBack - HoldMeshes.LeafFront) },
                    Position = new Vector3(s * half * 0.5f, HoldMeshes.LeafHigh * 0.5f, (HoldMeshes.LeafFront + HoldMeshes.LeafBack) * 0.5f),
                });
                // (the wheel stands out of it)
                body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = HoldMeshes.WheelHull(s).ToArray() } });
                leaf.AddChild(body);
                leaves[i] = (leaf, wheel);
            }
        }

        public IEnumerable<Node> Drawn => GetChildren().Concat(leaves.Where(l => l.Leaf != null).SelectMany(l => l.Leaf.GetChildren().Concat(l.Wheel.GetChildren())));

        public Vector3 InteractPoint => ToGlobal(new Vector3(0f, 1f, HoldMeshes.DoorZ - 0.6f));
        public float InteractRadius => 2.6f;
        public Vector3 MarkerPoint => ToGlobal(new Vector3(0f, 2f, HoldMeshes.DoorZ - 0.6f));
        public string InteractPrompt => Loc.T("Knock on the gate");
        public string InteractTitle => Loc.T("Gate");
        public string InteractVerb => Loc.T("Knock");
        public bool CanInteract(PlayerCharacter p) => p.Riding == null && answerIn < 0f && !Open && Along <= 0f;
        public void Interact(PlayerCharacter p) => Knock();

        public void Knock()
        {
            if (SharedWorld.Ask("hold_knock")) return;
            if (answerIn >= 0f || Open) return;
            knocks++;
            SharedWorld.Tell(null, "hold_knock", knocks.ToString());
            Sound();
            if (Opens) openIn = AnswerAfter + WheelAfter;
        }

        void Sound()
        {
            if (Knocking is AudioStreamWav s) { sound.Stream = s; sound.Play(); }
            bubbleT = 0f;
            bubble.Visible = false;
            answerIn = AnswerAfter;
        }

        void Set(bool open)
        {
            if (Open == open) return;
            Open = open;
            lonely = 0f;
            if (IsInsideTree() && Grinding is AudioStreamWav g) { moving.Stream = g; moving.Play(open ? 0f : WheelTime * 0.9f); }
        }

        /// <summary>The authority opens or shuts it, for everybody.</summary>
        public void Command(bool open)
        {
            if (SharedWorld.Follower || !Opens || Open == open) return;
            Set(open);
            SharedWorld.Tell(null, "hold_gate", open ? "1" : "0");
        }

        /// <summary>Makes its sounds beforehand (they take a moment).</summary>
        public static void Prepare() { _ = Knocking; _ = Horns; _ = Grinding; }

        /// <summary>Shut, at once: another world.</summary>
        public void Reset()
        {
            answerIn = openIn = -1f; bubbleT = 0f; knocks = 0; Open = false; Along = 0f;
            if (bubble != null) bubble.Visible = false;
            Move();
        }

        public void Step(float dt, GameWorld w)
        {
            if (bubbleT > 0f && (bubbleT -= dt) <= 0f) bubble.Visible = false;
            if (!SharedWorld.Follower) Keep(dt, w);
            float want = Open ? 1f : 0f;
            if (Along != want && (!Open || Along > 0f || Ready == null || Ready()))
            {
                Along = Mathf.MoveToward(Along, want, dt / Turning);
                Move();
            }
            if (answerIn < 0f || (answerIn -= dt) > 0f) return;
            answerIn = -1f;
            var lines = Opens ? Welcome : Shut;
            var line = SpokenLine.Unpack(SpokenLine.Pack(null, lines[(Math.Max(1, knocks) - 1) % lines.Length]));
            bubble.Text = line.Shown;
            bubble.Visible = true;
            bubbleT = Mathf.Clamp(1.8f + line.Shown.Length * 0.062f, 3.5f, 16f);
            if (Opens && Horns is AudioStreamWav h) { sound.Stream = h; sound.Play(); }
            if (w.Player.GlobalPosition.DistanceTo(GlobalPosition) < 40f) Events.Emit(Events.Spoke, new Speech(this, Voice, line.English));
        }

        /// <summary>The authority: opens it a while after the knock and to whoever comes from within, shuts it once they are gone,
        /// tells a newcomer how it stands.</summary>
        void Keep(float dt, GameWorld w)
        {
            foreach (var o in SharedWorld.Others) if (known.Add(o.NetId) && Open) SharedWorld.Tell(o, "hold_gate", "1");
            known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            if (!Opens) return;
            if (openIn >= 0f && (openIn -= dt) < 0f) Command(true);
            bool near = false, within = false;
            foreach (var a in SharedWorld.Everyone(w.Player))
            {
                var p = ToLocal(a.Ground);
                if (Mathf.Abs(p.Y) > 14f) continue;
                float d = new Vector2(p.X, p.Z - HoldMeshes.DoorZ).Length();
                near |= d < Stay;
                within |= d < FromWithin && p.Z > HoldMeshes.LeafBack && Mathf.Abs(p.X) < HallsPlan.PassHalf + 1f;
            }
            if (within) Command(true);
            if (!Open) return;
            lonely = near ? 0f : lonely + dt;
            if (lonely > StayFor) Command(false);
        }

        void Move()
        {
            float t = Along * Turning, turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(t / WheelTime, 0f, 1f)), u = Mathf.Clamp((t - WheelTime) / SlideTime, 0f, 1f);
            float away = (u * u * (3f - 2f * u)) * HoldMeshes.LeafAway;
            for (int i = 0; i < 2; i++)
            {
                var (leaf, wheel) = leaves[i];
                if (leaf == null) continue;
                leaf.Position = new Vector3((i == 0 ? -1f : 1f) * away, 0f, 0f);
                wheel.Rotation = new Vector3(0f, 0f, turn * Mathf.Tau);
                leaf.Visible = Along < 1f;
            }
        }
    }
}
