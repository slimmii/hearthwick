// What a character looks like: plain data (style ids and palette indices), saved as JSON. The style ids refer to the
// part registries in CharacterParts, so new hair / outfits / hats are added there and show up in the creator at once.
using System;
using System.Text.Json.Nodes;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public sealed class Appearance
    {
        public string Name = "Wren";
        public int Skin = 1;
        public string Hair = "bob";
        public int HairColor = 2;
        public string Eyes = "ovals";
        public int EyeColor = 0;
        public string Brows = "soft";
        public string Mouth = "smile";
        public string Nose = "none";
        public bool Blush = true;
        public string Outfit = "tunic";
        public int OutfitColor = 3;
        public int OutfitColor2 = 10;
        public int PantsColor = 13;
        public int ShoeColor = 13;
        public string Hat = "none";
        public int HatColor = 0;
        public string Extra = "none";
        public int ExtraColor = 0;
        public float Height = 1f;   // 0.9 .. 1.1
        public float Build = 1f;    // 0.85 .. 1.2
        public float HeadSize = 1f; // 0.9 .. 1.15

        // a dwarf of Emberhold's halls (CharacterParts.Dwarf.cs; Kin "": one of the valley's people, "dwarf_m", "dwarf_f"): the trade says
        // what they wear, the beard is a plait, a fork or a spade, a woman's hair plaits or a bun. Written only for them. Nobody is one by
        // the creator or by chance: a player is a dwarf only by becoming one of them.
        public string Kin = "";
        public string Trade = "smith";
        public string Beard = "plait";
        public bool Dwarf => Kin.Length > 0;
        public bool Woman => Kin == "dwarf_f";

        /// <summary>A whole new look for the same person: a dwarf stays one, and nobody else becomes one.</summary>
        public Appearance Another(Random r) => Dwarf ? CharacterParts.RandomDwarf(r, null, Woman) : Random(r);

        /// <summary>This look with some of its fields changed (as ToJson names them): one's kin is not among them.</summary>
        public Appearance With(JsonObject set)
        {
            var j = ToJson();
            foreach (var kv in set) if (kv.Key != "kin") j[kv.Key] = kv.Value?.DeepClone();
            return FromJson(j);
        }

        // as a mermaid (CharacterParts.Mermaid.cs; colours from Palette.Sea): the tail in place of the legs, what is worn
        // on top and on the head ("own": what they wear on land)
        public string Tail = "flowing";
        public string TailPattern = "fade";
        public int TailColor = 0;
        public int TailColor2 = 5;
        public int FinColor = 1;
        public string MerTop = "shells";
        public int MerTopColor = 7;
        public string MerHead = "star";
        public int MerHeadColor = 8;

        /// <summary>Worn as a mermaid now (only in the copy a rig builds from, CharacterRig.Mermaid; never saved or sent): the
        /// hat and the outfit are the mermaid's.</summary>
        public bool AsMermaid;
        /// <summary>An elf of the water lilies (CharacterParts.Elf.cs): what it wears in place of the outfit and the hat, and its ears
        /// (only in the look a rig is built from; never saved, sent or cloned).</summary>
        public ElfLook Elf;

        public Appearance Clone() => FromJson(ToJson());

        /// <summary>How many of the settings differ from another look's.</summary>
        public int Differences(Appearance o)
        {
            if (o == null) return int.MaxValue;
            var a = ToJson();
            var b = o.ToJson();
            int n = 0;
            foreach (var (k, v) in a) if (v?.ToJsonString() != b[k]?.ToJsonString()) n++;
            return n;
        }

        /// <summary>Is it the same figure, whatever it is called?</summary>
        public bool SameFigure(Appearance o) => o != null && Differences(o) - (Name != o.Name ? 1 : 0) == 0;

        public JsonObject ToJson()
        {
            var o = Plain();
            if (Dwarf) { o["kin"] = Kin; o["trade"] = Trade; o["beard"] = Beard; }
            return o;
        }

        JsonObject Plain() => new()
        {
            ["name"] = Name, ["skin"] = Skin, ["hair"] = Hair, ["hair_color"] = HairColor, ["eyes"] = Eyes, ["eye_color"] = EyeColor,
            ["brows"] = Brows, ["mouth"] = Mouth, ["nose"] = Nose, ["blush"] = Blush, ["outfit"] = Outfit, ["outfit_color"] = OutfitColor,
            ["outfit_color2"] = OutfitColor2, ["pants_color"] = PantsColor, ["shoe_color"] = ShoeColor, ["hat"] = Hat,
            ["hat_color"] = HatColor, ["extra"] = Extra, ["extra_color"] = ExtraColor, ["height"] = Height, ["build"] = Build,
            ["head_size"] = HeadSize, ["tail"] = Tail, ["tail_pattern"] = TailPattern, ["tail_color"] = TailColor, ["tail_color2"] = TailColor2,
            ["fin_color"] = FinColor, ["mer_top"] = MerTop, ["mer_top_color"] = MerTopColor, ["mer_head"] = MerHead, ["mer_head_color"] = MerHeadColor,
        };

        public static Appearance FromJson(JsonNode n)
        {
            var a = new Appearance();
            if (n is not JsonObject o) return a;
            string S(string k, string d) => o[k] is JsonValue v && v.TryGetValue(out string s) ? s : d;
            int I(string k, int d) => Num(o[k], out double x) ? (int)Math.Round(x) : d;
            float F(string k, float d) => Num(o[k], out double x) ? (float)x : d;
            bool B(string k, bool d) => o[k] is JsonValue v && v.TryGetValue(out bool x) ? x : d;
            a.Kin = S("kin", "") is "dwarf_m" or "dwarf_f" ? S("kin", "") : ""; a.Trade = S("trade", a.Trade); a.Beard = S("beard", a.Beard);
            a.Name = S("name", a.Name); a.Skin = I("skin", a.Skin); a.Hair = S("hair", a.Hair); a.HairColor = I("hair_color", a.HairColor);
            a.Eyes = S("eyes", a.Eyes); a.EyeColor = I("eye_color", a.EyeColor); a.Brows = S("brows", a.Brows); a.Mouth = S("mouth", a.Mouth);
            a.Nose = S("nose", a.Nose); a.Blush = B("blush", a.Blush); a.Outfit = S("outfit", a.Outfit); a.OutfitColor = I("outfit_color", a.OutfitColor);
            a.OutfitColor2 = I("outfit_color2", a.OutfitColor2); a.PantsColor = I("pants_color", a.PantsColor); a.ShoeColor = I("shoe_color", a.ShoeColor);
            a.Hat = S("hat", a.Hat); a.HatColor = I("hat_color", a.HatColor); a.Extra = S("extra", a.Extra); a.ExtraColor = I("extra_color", a.ExtraColor);
            a.Height = F("height", a.Height); a.Build = F("build", a.Build); a.HeadSize = F("head_size", a.HeadSize);
            a.Tail = S("tail", a.Tail); a.TailPattern = S("tail_pattern", a.TailPattern); a.TailColor = I("tail_color", a.TailColor); a.TailColor2 = I("tail_color2", a.TailColor2);
            a.FinColor = I("fin_color", a.FinColor); a.MerTop = S("mer_top", a.MerTop); a.MerTopColor = I("mer_top_color", a.MerTopColor);
            a.MerHead = S("mer_head", a.MerHead); a.MerHeadColor = I("mer_head_color", a.MerHeadColor);
            return a;
        }

        /// <summary>A number, whatever it was stored as: parsed JSON holds a JsonElement, but a JsonObject built in
        /// memory (ToJson, so Clone) holds the int or float itself, which TryGetValue&lt;double&gt; does not convert.</summary>
        static bool Num(JsonNode n, out double x)
        {
            x = 0;
            if (n is not JsonValue v) return false;
            if (v.TryGetValue(out double d)) { x = d; return true; }
            if (v.TryGetValue(out float f)) { x = f; return true; }
            if (v.TryGetValue(out int i)) { x = i; return true; }
            if (v.TryGetValue(out long l)) { x = l; return true; }
            return false;
        }

        static readonly string[] FirstNames =
        {
            "Wren", "Bramble", "Elsie", "Tobin", "Maple", "Rowan", "Hazel", "Pip", "Clover", "Alder", "Juniper", "Basil", "Fern",
            "Oswin", "Marigold", "Thistle", "Edda", "Godric", "Nettle", "Willa", "Barnaby", "Poppy", "Cedric", "Linnea", "Hob",
        };

        // Palette.Fabric indices: 0 red, 1 orange, 2 yellow, 3 lime, 4 green, 5 teal, 6 blue, 7 purple, 8 pink, 9 rose,
        // 10 cream, 11 white, 12 brown, 13 dark brown, 14 slate, 15 navy
        static readonly int[] Mains = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 12, 14, 15 };
        static readonly int[] Neutrals = { 10, 11, 12, 13 };
        static readonly int[][] Friends =
        {
            new[] { 2, 10, 15, 4 }, new[] { 5, 10, 13, 15 }, new[] { 0, 6, 4, 13 }, new[] { 2, 13, 8, 5 }, new[] { 2, 0, 10, 9 },
            new[] { 1, 2, 9, 10 }, new[] { 2, 0, 10, 9 }, new[] { 2, 9, 3, 10 }, new[] { 5, 6, 3, 10 }, new[] { 6, 5, 7, 11 },
            new[] { 6, 0, 4 }, new[] { 6, 0, 4 }, new[] { 2, 4, 0, 10 }, new[] { 2, 0, 10 }, new[] { 0, 6, 2, 10 }, new[] { 2, 0, 10, 9 },
        };
        static readonly int[] Trousers = { 12, 13, 13, 14, 15, 10 };

        /// <summary>A pleasant random villager: colours that go together (a main colour, an accent from neutrals or a
        /// friendly hue, earthy trousers and shoes) and the friendlier face styles more often.</summary>
        public static Appearance Random(Random r)
        {
            T Pick<T>(T[] arr) => arr[r.Next(arr.Length)];
            string Weighted(string[] ids, Func<string, double> w)
            {
                double total = 0;
                foreach (var id in ids) total += w(id);
                double x = r.NextDouble() * total;
                foreach (var id in ids) { x -= w(id); if (x <= 0) return id; }
                return ids[^1];
            }
            int main = Pick(Mains);
            int accent = r.NextDouble() < 0.5 ? Pick(Neutrals) : Pick(Friends[main]);
            if (accent == main) accent = 10;
            int pants = Pick(Trousers);
            if (pants == main) pants = 13;
            int hatC = r.NextDouble() switch { < 0.45 => accent, < 0.75 => main, _ => Pick(Neutrals) };
            var a = new Appearance
            {
                Name = Pick(FirstNames),
                Skin = r.Next(Palette.Skin.Length - 1),
                Hair = Pick(CharacterParts.Hair.Ids),
                HairColor = r.Next(r.NextDouble() < 0.82 ? 9 : Palette.Hair.Length),
                Eyes = Weighted(CharacterParts.Eyes.Ids, id => id switch { "ovals" => 3, "lashes" => 2, "round" => 2, "dots" => 2, "happy" => 0.6, "wink" => 0.4, _ => 1 }),
                EyeColor = r.NextDouble() < 0.6 ? 0 : r.Next(Palette.Eyes.Length),
                Brows = Weighted(CharacterParts.Brows.Ids, id => id == "none" ? 0.3 : id == "soft" ? 2 : 1),
                Mouth = Weighted(CharacterParts.Mouths.Ids, id => id switch { "smile" => 3, "grin" => 1.2, "o" => 0.4, "beard" => 0.8, "moustache" => 0.6, "cheeky" => 0.6, _ => 1 }),
                Nose = r.NextDouble() < 0.7 ? "none" : Pick(CharacterParts.Noses.Ids),
                Blush = r.NextDouble() < 0.6,
                Outfit = Pick(CharacterParts.Outfits.Ids),
                OutfitColor = main,
                OutfitColor2 = accent,
                PantsColor = pants,
                ShoeColor = r.NextDouble() < 0.6 ? 13 : r.NextDouble() < 0.7 ? 12 : 15,
                Hat = r.NextDouble() < 0.5 ? "none" : Weighted(CharacterParts.Hats.Ids, id => id == "none" ? 0 : id == "crown" ? 0.3 : id == "helmet" ? 0.5 : 1),
                HatColor = hatC,
                Extra = r.NextDouble() < 0.6 ? "none" : Pick(CharacterParts.Extras.Ids),
                ExtraColor = Pick(Friends[main]),
                Height = 0.92f + (float)r.NextDouble() * 0.16f,
                Build = 0.9f + (float)r.NextDouble() * 0.25f,
                HeadSize = 0.95f + (float)r.NextDouble() * 0.15f,
            };
            // (a tail to go with it, out of a stream of its own: the look itself stays what the seed always gave)
            a.RandomTail(new Random(main * 101 + accent * 7 + a.HairColor * 1009 + a.Skin));
            return a;
        }

        // Palette.Sea: 0 teal, 1 aqua, 2 sky, 3 blue, 4 navy, 5 violet, 6 purple, 7 pink, 8 coral, 9 red, 10 orange, 11 gold,
        // 12 lime, 13 green, 14 pearl, 15 slate. A tail's colour, its second one, its fins, the top.
        static readonly int[][] SeaSets =
        {
            new[] { 0, 5, 1, 7 }, new[] { 14, 10, 8, 14 }, new[] { 2, 14, 2, 13 }, new[] { 11, 6, 11, 7 }, new[] { 13, 11, 12, 11 }, new[] { 5, 7, 7, 1 },
            new[] { 4, 1, 2, 14 }, new[] { 7, 11, 14, 5 }, new[] { 9, 11, 10, 11 }, new[] { 15, 0, 1, 0 }, new[] { 1, 14, 0, 8 }, new[] { 6, 2, 5, 2 },
        };

        /// <summary>A random mermaid's tail, top and headpiece (colours that go together); the rest of the look stays.</summary>
        public void RandomTail(Random r)
        {
            T Pick<T>(T[] arr) => arr[r.Next(arr.Length)];
            var set = Pick(SeaSets);
            Tail = Pick(CharacterParts.Tails.Ids); TailPattern = Pick(CharacterParts.TailPatterns.Ids);
            TailColor = set[0]; TailColor2 = set[1]; FinColor = set[2]; MerTopColor = set[3];
            string[] tops = Array.FindAll(CharacterParts.MerTops.Ids, t => t != "own"), heads = Array.FindAll(CharacterParts.MerHeads.Ids, t => t != "own");
            MerTop = Pick(tops); MerHead = Pick(heads);
            if (MerTop == "kelp") MerTopColor = r.Next(2) == 0 ? 13 : 12;
            MerHeadColor = r.Next(2) == 0 ? 8 : set[1];
        }

        /// <summary>Takes over another look's mermaid: its tail, top and headpiece.</summary>
        public void CopyTail(Appearance o)
        {
            Tail = o.Tail; TailPattern = o.TailPattern; TailColor = o.TailColor; TailColor2 = o.TailColor2; FinColor = o.FinColor;
            MerTop = o.MerTop; MerTopColor = o.MerTopColor; MerHead = o.MerHead; MerHeadColor = o.MerHeadColor;
        }

        // palette lookups (indices wrap so old saves never break)
        public Godot.Color SkinC => Palette.Skin[Mod(Skin, Palette.Skin.Length)];
        Godot.Color Of(Godot.Color[] theirs, Godot.Color[] dwarves, int i) { var p = Dwarf ? dwarves : theirs; return p[Mod(i, p.Length)]; }
        public Godot.Color HairC => Of(Palette.Hair, Palette.DwarfHair, HairColor);
        public Godot.Color EyeC => Palette.Eyes[Mod(EyeColor, Palette.Eyes.Length)];
        public Godot.Color OutfitC => Of(Palette.Fabric, Palette.DwarfCloth, OutfitColor);
        public Godot.Color Outfit2C => Of(Palette.Fabric, Palette.DwarfCloth, OutfitColor2);
        public Godot.Color PantsC => Of(Palette.Fabric, Palette.DwarfCloth, PantsColor);
        public Godot.Color ShoeC => Palette.Fabric[Mod(ShoeColor, Palette.Fabric.Length)];
        public Godot.Color HatC => Palette.Fabric[Mod(HatColor, Palette.Fabric.Length)];
        public Godot.Color ExtraC => Palette.Fabric[Mod(ExtraColor, Palette.Fabric.Length)];
        static Godot.Color Sea(int i) => Palette.Sea[Mod(i, Palette.Sea.Length)];
        public Godot.Color TailC => Sea(TailColor);
        public Godot.Color Tail2C => Sea(TailColor2);
        public Godot.Color FinC => Sea(FinColor);
        public Godot.Color MerTopC => Sea(MerTopColor);
        public Godot.Color MerHeadC => Sea(MerHeadColor);
        static int Mod(int i, int n) => ((i % n) + n) % n;
    }
}
