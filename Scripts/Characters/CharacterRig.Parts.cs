// What a rig's meshes are made of, a part at a time and apart from its nodes: Build asks for each as it comes to it, or takes what
// Bake built before, off the main thread, which leaves only the uploads to it (somebody who turns up while one plays).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        Dictionary<string, MeshBuilder> baked;

        static string Sided(string part, int side) => part + (side < 0 ? "L" : "R");

        internal static (float W, float D) Torso(Appearance a) => (TorsoW * Mathf.Clamp(a.Build, 0.8f, 1.3f), TorsoD * Mathf.Lerp(1f, a.Build, 0.5f));

        static ExtraPart ExtraOf(Appearance a)
        {
            var extra = Extras.GetOrFirst(a.Extra);
            return a.AsMermaid && extra.Bone != Bone.Head ? Extras.GetOrFirst("none") : extra;
        }

        /// <summary>Builds the parts of a look off the main thread, once some figure was built on it (the materials exist then); a
        /// skirt that hangs and a mermaid's tail are left to Build. Hand what comes of it to Build, once.</summary>
        public static Task<Dictionary<string, MeshBuilder>> Bake(Appearance a)
        {
            var elf = a.Elf;
            a = a.Clone();
            a.Elf = elf;
            var parts = new List<string> { "Torso", "Head", "EyesOpen", "EyesClosed", "EyesHappy" };
            foreach (var p in new[] { "UpperArm", "Forearm", "Thigh", "Shin", "Foot" }) { parts.Add(p + "L"); parts.Add(p + "R"); }
            if (ExtraOf(a).Bone == Bone.Back) parts.Add("Back");
            return Task.Run(() =>
            {
                var made = new Dictionary<string, MeshBuilder>();
                foreach (var p in parts) made[p] = BuildPart(p, a).PrepareAll();
                return made;
            });
        }

        /// <summary>Makes the meshes of what Bake made, so many as a frame can spare (one at least), for the Build to come: all of somebody at
        /// once is a hundred buffers. Are they all made?</summary>
        public static bool MakeSome(Dictionary<string, MeshBuilder> parts, double ms = 2.5)
        {
            if (PlainMeshes.Unseen) return true;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            foreach (var b in parts.Values)
                if (b.MakeAhead() && System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds >= ms) return false;
            return true;
        }

        /// <summary>Builds the look of `a` from the parts Bake made of it.</summary>
        public void Build(Appearance a, Dictionary<string, MeshBuilder> parts) { baked = parts; Build(a); }

        /// <summary>Counts the looks it was given: one that is overtaken by another is never put on.</summary>
        int looks;

        /// <summary>Another look for somebody who stands there already, once its parts are made off the main thread (built on it they hold
        /// the game up for a twentieth of a second and more); till then they are as they were. then: what comes after.</summary>
        public async void Dress(Appearance a, Action then = null)
        {
            int mine = ++looks;
            Dictionary<string, MeshBuilder> parts = null;
            try { parts = await Bake(a); }
            catch (Exception e) { GD.PrintErr($"[rig] {a.Name}: {e}"); }
            if (!IsInstanceValid(this) || mine != looks) return;
            Build(a, parts);
            then?.Invoke();
        }

        /// <summary>One part of a look (any thread, once its materials exist).</summary>
        static MeshBuilder BuildPart(string part, Appearance a, Action<string> mark = null)
        {
            using var jaw = a.Dwarf ? HeadShape.Jaw(a.Woman ? 0.075f : 0.035f) : null;
            var outfit = OutfitOf(a);
            var extra = ExtraOf(a);
            var (tw, td) = Torso(a);
            MeshBuilder Limb(Finish f, Action<MeshBuilder, Appearance, OutfitPart, int> build)
            {
                var b = Sculpt(a, f);
                build(b, a, outfit, part[^1] == 'L' ? -1 : 1);
                return b;
            }
            MeshBuilder Eye(Action<MeshBuilder> build)
            {
                var b = new MeshBuilder { Finish = Finish.Gloss, Shade = 0f };
                using (b.PushXf(new Vector3(0, -EyeY, 0))) build(b);
                return b;
            }
            switch (part)
            {
                case "Torso":
                    var tb = Sculpt(a, Finish.Cloth);
                    tb.Coarse = 1;   // (clothing layers are offset from the torso's surface: coarser, they cut through each other)
                    outfit.Build(tb, a, tw, td);
                    if (DwarfBody(a)) return tb;
                    tb.Cylinder(new Vector3(0, TorsoH - 0.03f, 0), new Vector3(0, TorsoH + 0.06f, 0), 0.056f, 0.054f, a.SkinC, 14, false, false);
                    if (extra.Bone == Bone.Torso) extra.Build(tb, a, tw, td);
                    return tb;
                case "Back":
                    var bb = Sculpt(a, Finish.Cloth);
                    extra.Build(bb, a, tw, td);
                    return bb;
                case "Head":
                    var center = new Vector3(0, HH + HeadLift, 0);
                    var hair = Hair.GetOrFirst(a.Hair);
                    var hat = HatOf(a);
                    var hb = Sculpt(a, Finish.Cloth);
                    using (hb.PushXf(center))
                    {
                        using (hb.Of(Finish.Skin)) HeadShape.Build(hb, a.SkinC, Rich ? Complexion(a) : null);
                        mark?.Invoke("head");
                        if (a.Dwarf) { hb.Coarse = 1; BuildDwarfHead(hb, a); return hb; }
                        // (the face stays fine: its features are small and lie on the head's true curve)
                        int coarse = hb.Coarse;
                        hb.Coarse = 1;
                        using (hb.Of(Finish.Skin))
                        {
                            if (!hair.HidesEars && !hat.Encloses) BuildEars(hb, a);
                            if (a.Blush) BuildBlush(hb, a);
                            Noses.GetOrFirst(a.Nose).Build(hb, a);
                        }
                        using (hb.Of(Finish.Plain)) Mouths.GetOrFirst(a.Mouth).Build(hb, a);
                        using (hb.Of(Finish.Hair)) Brows.GetOrFirst(a.Brows).Build(hb, a);
                        hb.Coarse = coarse;
                        mark?.Invoke("face");
                        using (hb.Of(Finish.Hair)) hair.Build(hb, a);
                        mark?.Invoke("hair");
                        hat.Build(hb, a);
                        mark?.Invoke("hat");
                        if (extra.Bone == Bone.Head) extra.Build(hb, a, tw, td);
                    }
                    return hb;
                case "EyesOpen" when a.Dwarf && !a.Woman: return Eye(b => { foreach (float s in new[] { -1f, 1f }) IrisEye(b, a, s, 0.039f, 0.05f); });
                case "EyesOpen": return Eye(b => Eyes.GetOrFirst(a.Eyes).Build(b, a));
                case "EyesClosed": return Eye(b => BuildClosedEyes(b, a, false));
                case "EyesHappy": return Eye(b => BuildClosedEyes(b, a, true));
                case "UpperArmL": case "UpperArmR": return Limb(Finish.Cloth, BuildUpperArm);
                case "ForearmL": case "ForearmR": return Limb(Finish.Cloth, BuildForearm);
                case "ThighL": case "ThighR": return Limb(Finish.Cloth, BuildThigh);
                case "ShinL": case "ShinR": return Limb(Finish.Cloth, BuildShin);
                case "FootL": case "FootR": return Limb(Finish.Leather, BuildFoot);
                default: throw new ArgumentException(part);
            }
        }
    }
}
