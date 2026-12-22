// What things are made of. A builder of a toon mesh writes a finish into every vertex's alpha (Shaders/toon.gdshader reads
// it there: its highlight, its grain, how much sky it mirrors), so wood, brass and wool share one material and one draw
// call. Nobody has to say it for each part: the palette's colours are of something (Palette.Wood is wood, Palette.Iron is
// metal, and so are their darker and lighter shades), and MeshBuilder.Finish says it for a stretch of building where the
// colour cannot (a red tunic is cloth, a red buffer beam is paint).
using System.Collections.Concurrent;
using Godot;

namespace Hearthwick.Art
{
    /// <summary>In the order of toon.gdshader's tables. Auto (only for MeshBuilder.Finish): by the colour.</summary>
    public enum Finish : byte { Plain, Wood, Metal, Gloss, Cloth, Fur, Stone, Skin, Hair, Wet, Leather, Glass, Straw, Clay, Auto = 255 }

    public static class Finishes
    {
        /// <summary>The colours that are of something: their shades (Darkened, Lightened) are of it too.</summary>
        static readonly (Color C, Finish F)[] Families =
        {
            (Palette.Wood, Finish.Wood), (Palette.WoodDark, Finish.Wood), (Palette.WoodLight, Finish.Wood), (Palette.Hex("#8a5a3a"), Finish.Wood),
            (Palette.Iron, Finish.Metal), (Palette.Hex("#3e4049"), Finish.Metal), (Palette.Gold, Finish.Metal), (Palette.Metal[0], Finish.Metal),
            (Palette.Metal[1], Finish.Metal), (Palette.Metal[3], Finish.Metal), (Palette.Hex("#e3b54e"), Finish.Metal), (Palette.Hex("#e0ad3e"), Finish.Metal),
            (Palette.Stone, Finish.Stone), (Palette.StoneDark, Finish.Stone), (Palette.Hex("#c9c6bd"), Finish.Stone),
            (Palette.Straw, Finish.Straw), (Palette.Hex("#b08a5a"), Finish.Straw), (Palette.Cloth, Finish.Cloth), (Palette.Hex("#d8c39a"), Finish.Cloth),
            (Palette.Hex("#7a4a2e"), Finish.Leather), (Palette.Hex("#c96f45"), Finish.Clay), (Palette.Hex("#d98a5a"), Finish.Clay),
            (Palette.Glass, Finish.Glass), (Palette.Ink, Finish.Gloss),
        };

        static readonly ConcurrentDictionary<uint, Finish> known = new();

        /// <summary>What a colour of the palette (or a shade of one) is made of; Plain for any other.</summary>
        public static Finish Of(Color c)
        {
            uint key = c.ToRgba32() | 0xFF;
            if (known.TryGetValue(key, out var f)) return f;
            f = Finish.Plain;
            foreach (var (fc, ff) in Families) if (ShadeOf(c, fc)) { f = ff; break; }
            return known[key] = f;
        }

        /// <summary>Whether c is base, darkened or lightened (as Color.Darkened and Lightened do it).</summary>
        public static bool ShadeOf(Color c, Color of)
        {
            const float eps = 0.012f;
            float sum = of.R + of.G + of.B, k = (c.R + c.G + c.B) / Mathf.Max(sum, 1e-4f);
            if (k <= 1.001f) return k > 0.35f && Near(c.R, of.R * k) && Near(c.G, of.G * k) && Near(c.B, of.B * k);
            float t = (c.R + c.G + c.B - sum) / Mathf.Max(3f - sum, 1e-4f);
            return t < 0.6f && Near(c.R, of.R + (1 - of.R) * t) && Near(c.G, of.G + (1 - of.G) * t) && Near(c.B, of.B + (1 - of.B) * t);
            static bool Near(float a, float b) => Mathf.Abs(a - b) < eps;
        }

        /// <summary>The vertex alpha that says it (steps of 8 / 255, so it survives the 8 bits a mesh keeps).</summary>
        public static float Alpha(Finish f) => 1f - (byte)f * 8f / 255f;
    }
}
