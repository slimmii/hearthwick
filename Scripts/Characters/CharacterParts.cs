// Every customisable part of a character, as registries of small mesh builders. Head parts are built around the head's
// centre (the head is a rounded, slightly squarish shape of half size HW x HH x HD, see HeadShape; the face looks along
// -Z); outfits are built in torso space (y = 0 at the waist / hip pivot, the torso's top at TorsoH); extras say which
// bone they go on. The styles live in CharacterParts.Face / Hair / Hats / Outfits / Extras.cs.
// Add a style: Hair.Add(new Part("id", "Name", (b, a) => { ... })) - the creator lists it automatically.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.Characters
{
    public sealed class Part : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        public readonly Action<MeshBuilder, Appearance> Build;
        public Part(string id, string name, Action<MeshBuilder, Appearance> build) { Id = id; Name = name; Build = build; }

        /// <summary>Hats: the head height (head-centre space) of the hat's lower rim. Hair above it is kept within
        /// Shell.HatFit of the head so the hat fits over it, and tall hair pieces are left out. NaN: covers no hair.</summary>
        public float Covers { get; init; } = float.NaN;
        /// <summary>Hats that are a band round the head, open on top: the hair over them shows.</summary>
        public bool Circlet { get; init; }
        /// <summary>Hats that enclose the head (hoods): long hair and hair pieces are left out too.</summary>
        public bool Encloses { get; init; }
        /// <summary>Hair: covers the ears (none are built).</summary>
        public bool HidesEars { get; init; }
    }

    public sealed class OutfitPart : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>Builds the torso (and short skirts) in torso space: (builder, appearance, torso width, torso depth).</summary>
        public readonly Action<MeshBuilder, Appearance, float, float> Build;
        /// <summary>Optional long skirt / robe, built on its own pivot at the waist so riding and sitting can lift it.</summary>
        public Action<MeshBuilder, Appearance, float, float> BuildSkirt;
        public Func<Appearance, Color> Sleeve = a => a.OutfitC;
        public Func<Appearance, Color> Hand = a => a.SkinC;
        public Func<Appearance, Color> Legs = a => a.PantsC;
        /// <summary>The forearm (null: the sleeve), e.g. bare arms under short sleeves or gauntlets.</summary>
        public Func<Appearance, Color> Forearm;
        /// <summary>A cuff at the wrist (null: none).</summary>
        public Func<Appearance, Color> Cuff;
        /// <summary>The lower leg (null: the legs), e.g. stockings or greaves.</summary>
        public Func<Appearance, Color> Shin;
        public bool WideSleeves;
        public bool PuffSleeves;
        /// <summary>The shoulder puffs' colour (null: the sleeve).</summary>
        public Func<Appearance, Color> Puff;
        /// <summary>Plate armour over the shoulders.</summary>
        public bool Pauldrons;
        /// <summary>A ProcTex pattern for the sleeves / legs (e.g. chainmail), null for plain cloth.</summary>
        public string SleevePattern, LegPattern;
        /// <summary>Trousers rolled up into a cuff above the shoes.</summary>
        public bool RolledCuffs;
        /// <summary>Footwear: boots, shoes, sabatons, slippers.</summary>
        public string Shoes = "boots";
        public OutfitPart(string id, string name, Action<MeshBuilder, Appearance, float, float> build) { Id = id; Name = name; Build = build; }
    }

    /// <summary>Where an extra goes: the head, the torso, or its own pivot on the upper back that sways (capes).</summary>
    public enum Bone { Head, Torso, Back }

    public sealed class ExtraPart : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        public readonly Bone Bone;
        public readonly Action<MeshBuilder, Appearance, float, float> Build;
        public ExtraPart(string id, string name, Bone bone, Action<MeshBuilder, Appearance, float, float> build) { Id = id; Name = name; Bone = bone; Build = build; }
    }

    public static partial class CharacterParts
    {
        // the head, around its centre
        public const float HW = 0.29f, HH = 0.27f, HD = 0.26f, HR = 0.16f;
        // the body (before the appearance's scales)
        public const float HipY = 0.40f, TorsoH = 0.42f, TorsoW = 0.34f, TorsoD = 0.25f, LegLen = 0.33f, ArmLen = 0.27f;
        public const float FaceZ = -HD;

        public static readonly Registry<Part> Hair = new();
        public static readonly Registry<Part> Eyes = new();
        public static readonly Registry<Part> Brows = new();
        public static readonly Registry<Part> Mouths = new();
        public static readonly Registry<Part> Noses = new();
        public static readonly Registry<Part> Hats = new();
        public static readonly Registry<OutfitPart> Outfits = new();
        public static readonly Registry<ExtraPart> Extras = new();

        static readonly Color Leather = Palette.Hex("#6b4129");
        static readonly Color LeatherDark = Palette.Hex("#4a2c1c");
        static readonly Color Lip = Palette.Hex("#7a2f35");
        static readonly Color White = Palette.White;
        static readonly Color Linen = Palette.Hex("#f1e6cf");
        static readonly Color Sole = Palette.Hex("#3b2a22");
        static readonly Color Brass = Palette.Hex("#e0ad3e");

        static CharacterParts()
        {
            RegisterHair();
            RegisterFace();
            RegisterHats();
            RegisterOutfits();
            RegisterExtras();
            RegisterMermaid();
        }

        /// <summary>The worn hat's part (for hair that has to fit under it).</summary>
        public static Part HatOf(Appearance a) => a.Dwarf ? Hats.Get("none") : a.Elf != null ? a.Elf.Cap ? ElfCap : Hats.Get("flowers") : a.AsMermaid && a.MerHead != "own" ? MerHeads.GetOrFirst(a.MerHead) : Hats.GetOrFirst(a.Hat);
        /// <summary>Has it a dwarf's body? (One of them as a mermaid keeps the head and the beard and swims as everybody does.)</summary>
        public static bool DwarfBody(Appearance a) => a.Dwarf && !a.AsMermaid;
        /// <summary>What is worn on the body: the outfit, or a mermaid's top.</summary>
        public static OutfitPart OutfitOf(Appearance a) => DwarfBody(a) ? DwarfWear : a.Elf != null ? ElfDress : a.AsMermaid && a.MerTop != "own" ? MerTops.GetOrFirst(a.MerTop) : Outfits.GetOrFirst(a.Outfit);
    }
}
