// A dwarf in stone: the two founders of the halls, either side of the Great Forge (Dwarves/HoldMeshes.Halls.cs). It is the figure
// everybody has (CharacterRig puts the same parts on the same joints), in one mesh, its eyes shut, standing still for good.
using System;
using Godot;
using Hearthwick.Art;
using V3 = Godot.Vector3;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        /// <summary>How an arm is held: forward at the shoulder, bent at the elbow, out from the side (degrees), what is in the hand (its
        /// middle, the haft along z, in metres).</summary>
        public readonly record struct StatueArm(float Pitch, float Elbow, float Out, Action<MeshBuilder> Holds = null);

        /// <summary>The statue, its soles at the origin, facing -z, as large as the living one. Whoever builds it paints it over.</summary>
        public static void DwarfStatue(MeshBuilder b, Appearance a, StatueArm left, StatueArm right)
        {
            using var jaw = HeadShape.Jaw(a.Woman ? 0.075f : 0.035f);
            using var scaled = b.PushXf(new Transform3D(Basis.FromScale(V3.One * DwarfScale), V3.Zero));
            using var hips = b.PushXf(new V3(0f, HipY, 0f));
            var outfit = OutfitOf(a);
            var (tw, td) = CharacterRig.Torso(a);
            Transform3D At(V3 p, float x = 0f, float z = 0f) => new(new Basis(V3.Back, Mathf.DegToRad(z)) * new Basis(V3.Right, Mathf.DegToRad(x)), p);
            using (b.Of(Finish.Cloth)) outfit.Build(b, a, tw, td);
            using (b.PushXf(new Transform3D(Basis.FromScale(V3.One / DwarfScale), new V3(0f, TorsoH, 0f))))
            using (b.PushXf(new V3(0f, HH + CharacterRig.HeadLift, 0f)))
            {
                HeadShape.Build(b, a.SkinC, null);
                BuildDwarfHead(b, a, stone: true);
                BuildClosedEyes(b, a, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var arm = s < 0 ? left : right;
                using (b.PushXf(At(new V3(s * DwarfShoulderX(a), DwarfShoulderY, 0f) / DwarfScale, arm.Pitch, s * arm.Out)))
                {
                    BuildUpperArm(b, a, outfit, s);
                    using (b.PushXf(At(new V3(0f, -DwarfUpper / DwarfScale, 0f), arm.Elbow)))
                    {
                        BuildForearm(b, a, outfit, s);
                        if (arm.Holds != null) using (b.PushXf(Small)) using (b.PushXf(new V3(-s * 0.006f, -DwarfFore - 0.07f, 0f))) arm.Holds(b);
                    }
                }
                using (b.PushXf(new V3(s * DwarfHipX / DwarfScale, 0.02f, 0f)))
                {
                    BuildThigh(b, a, outfit, s);
                    using (b.PushXf(new V3(0f, -ThighLen, 0f)))
                    {
                        BuildShin(b, a, outfit, s);
                        using (b.PushXf(new V3(0f, -ShinLen, 0f))) BuildFoot(b, a, outfit, s);
                    }
                }
            }
        }
    }
}
