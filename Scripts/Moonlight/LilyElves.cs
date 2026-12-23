// An elf of the water lilies as it is seen: the game's own figure in petals (Characters/CharacterParts.Elf.cs), half as tall, with
// two pairs of wings that flutter. LilyElvesFeature.cs has seven of them dance; --character-gallery=elves lines them up.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Moonlight.Model;

namespace Hearthwick.Moonlight
{
    public sealed partial class LilyElves : Node3D
    {
        /// <summary>How tall one is beside a person (the one in the middle a little more).</summary>
        public const float Size = 0.54f, LeadSize = 0.64f;

        static readonly (string Main, string Tip, bool Cap, string Hair, int HairC, int Eyes, int Skin)[] Looks =
        {
            ("#f4a9c4", "#fff1f4", true, "short", 4, 2, 0), ("#b9a3e3", "#f3ecff", false, "long", 1, 4, 1), ("#f7ead0", "#f2a0bd", true, "bob", 6, 1, 0),
            ("#9fd3d8", "#f0fbf6", false, "pigtails", 8, 1, 2), ("#f3c26b", "#fff3d6", true, "curly", 2, 3, 4), ("#a9d08e", "#f6fbe2", false, "bun", 3, 2, 1),
            ("#fff6ee", "#f7c9d8", false, "wavy", 5, 4, 0),
        };

        /// <summary>The look of elf k (the last is the one in the middle).</summary>
        public static Appearance Look(int k)
        {
            var l = Looks[k % Looks.Length];
            return new Appearance
            {
                Name = "Elf", Skin = l.Skin, Hair = l.Hair, HairColor = l.HairC, Eyes = "ovals", EyeColor = l.Eyes, Brows = "soft", Mouth = "smile", Nose = "none", Blush = true,
                Outfit = "tunic", Hat = "none", Extra = "none", HatColor = 9, Height = 1f, Build = 0.9f, HeadSize = 1.05f,
                Elf = new ElfLook(Palette.Hex(l.Main), Palette.Hex(l.Tip), l.Cap),
            };
        }

        static readonly Mesh[] wings = new Mesh[2];
        static ShaderMaterial wingMat;

        /// <summary>Wings on a rig's back: the left pair's pivot and the right pair's (turned about the upright, they flutter).</summary>
        public static (Node3D L, Node3D R) AddWings(CharacterRig rig)
        {
            wingMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/elfwing.gdshader"), RenderPriority = 1 };
            var body = rig.GetNode<Node3D>("Body");
            Node3D Side(int s)
            {
                int i = s < 0 ? 0 : 1;
                wings[i] ??= CharacterParts.BuildElfWings(wingMat, s).ToMesh();
                var n = new Node3D { Name = s < 0 ? "WingL" : "WingR", Position = new Vector3(s * 0.03f, 0.27f, 0.13f) };
                n.AddChild(new MeshInstance3D { Mesh = wings[i], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                body.AddChild(n);
                return n;
            }
            return (Side(-1), Side(1));
        }

        public CharacterRig Rig { get; private set; }
        Node3D left, right;

        /// <summary>Elf k of the parts baked of its look (LilyElvesFeature: off the main thread), or built here and now.</summary>
        public static LilyElves New(int k, Dictionary<string, MeshBuilder> parts = null)
        {
            var e = new LilyElves { Name = "Elf" + k, Rig = new CharacterRig { Name = "Rig", Pose = RigPose.Dance }, Visible = false };
            e.AddChild(e.Rig);
            e.Rig.Build(Look(k), parts);
            (e.left, e.right) = AddWings(e.Rig);
            return e;
        }

        /// <summary>Stands it at `at` (its feet), facing yaw, out of the lily as far as it has come, at a moment of the dance.</summary>
        public void Show(Vector3 at, float yaw, float size, in ElfMoment m, float clock, int k)
        {
            bool on = m.Out > 0.02f;
            Visible = on;
            Rig.Animate = on;
            if (!on) return;
            Position = at;
            Rotation = new Vector3(0f, yaw, 0f);
            // (it comes up out of the flower's heart, growing)
            Scale = Vector3.One * (size * m.Out);
            Rig.Dance = m.Pose;
            // the wings: a slow breath at rest, a blur aloft
            float beat = Mathf.Lerp(3f, 46f, m.Flutter * m.Flutter), open = 0.12f + Mathf.Lerp(0.18f, 0.55f, m.Flutter) * Mathf.Sin(phase);
            phase = Mathf.Wrap(phase + beat * (clock - was is > 0f and < 0.2f ? clock - was : 0.016f), 0f, Mathf.Tau);
            was = clock;
            left.Rotation = new Vector3(0f, open, 0f);
            right.Rotation = new Vector3(0f, -open, 0f);
        }
        float phase, was;
    }
}
