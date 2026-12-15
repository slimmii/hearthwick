// Named colours: the cozy, saturated-but-soft look. Swatch lists are what the character creator and the paint tools offer.
using Godot;

namespace Hearthwick.Art
{
    public static class Palette
    {
        public static Color Hex(string h) => Color.FromHtml(h);

        // wood and stone
        public static readonly Color WoodDark = Hex("#6b4129");
        public static readonly Color Wood = Hex("#9a6640");
        public static readonly Color WoodLight = Hex("#c8915e");
        public static readonly Color Stone = Hex("#a7a59f");
        public static readonly Color StoneDark = Hex("#76736e");
        public static readonly Color Plaster = Hex("#f4e6c8");
        public static readonly Color Iron = Hex("#4d4f57");
        public static readonly Color Gold = Hex("#f2c14e");
        public static readonly Color Straw = Hex("#e8c46a");
        public static readonly Color Cloth = Hex("#d9cfb4");
        public static readonly Color Leaf = Hex("#5fae4b");
        public static readonly Color LeafDark = Hex("#3f8a3a");
        public static readonly Color Glass = Hex("#ffe7a3");
        public static readonly Color Ink = Hex("#2a2320");
        public static readonly Color White = Hex("#fbf7ee");

        public static readonly Color[] Skin =
        {
            Hex("#ffe0c7"), Hex("#f9d1b0"), Hex("#efbf95"), Hex("#d9a273"), Hex("#b97f54"), Hex("#8f5b3a"), Hex("#6a4029"), Hex("#c9e4a8"),
        };

        public static readonly Color[] Hair =
        {
            Hex("#2b211d"), Hex("#5b3a26"), Hex("#8b5a33"), Hex("#c98b4a"), Hex("#e9c46a"), Hex("#f4e3b0"), Hex("#c4473a"),
            Hex("#a9a9a9"), Hex("#f0efe9"), Hex("#4f6bd8"), Hex("#d76fb0"), Hex("#57a35a"),
        };

        public static readonly Color[] Eyes =
        {
            Hex("#2a2320"), Hex("#4a7bd1"), Hex("#4f9a4f"), Hex("#7a4a2b"), Hex("#8a5ac9"),
        };

        public static readonly Color[] Fabric =
        {
            Hex("#d9553f"), Hex("#e98a3a"), Hex("#f2c14e"), Hex("#8dbf4f"), Hex("#3f9a6a"), Hex("#3fa7b8"), Hex("#4f6bd8"),
            Hex("#7d5bc9"), Hex("#d76fb0"), Hex("#f3a6b8"), Hex("#f4e6c8"), Hex("#fbf7ee"), Hex("#9a6640"), Hex("#6b4129"),
            Hex("#5a5f6e"), Hex("#2f3340"),
        };

        /// <summary>A mermaid's tail, fins, top and headpiece.</summary>
        public static readonly Color[] Sea =
        {
            Hex("#2fa7a0"), Hex("#55c9c4"), Hex("#5cb8e6"), Hex("#4f6bd8"), Hex("#2f4583"), Hex("#6a5fd0"), Hex("#9a58c0"), Hex("#e88cc0"),
            Hex("#f2806b"), Hex("#d9473f"), Hex("#ee7f3b"), Hex("#f2c14e"), Hex("#9fc75a"), Hex("#3f9a6a"), Hex("#f7efe2"), Hex("#4a5164"),
        };

        public static readonly Color[] Metal = { Hex("#b9bcc4"), Hex("#8a8d96"), Hex("#f2c14e"), Hex("#c98b4a") };

        /// <summary>How many of WallPaint and RoofPaint are the land's (what is painted by chance keeps to those).</summary>
        public const int LandWallPaints = 12, LandRoofPaints = 10;

        public static readonly Color[] WallPaint =
        {
            Hex("#f4e6c8"), Hex("#fbf7ee"), Hex("#f6d9a8"), Hex("#f3c6b0"), Hex("#d9e8c4"), Hex("#c9dcef"), Hex("#e8d0ef"),
            Hex("#f2c14e"), Hex("#e3a07a"), Hex("#a7a59f"), Hex("#c8915e"), Hex("#9a6640"),
            // the sea's: shell pink, coral, sea glass, lilac pearl, sand
            Hex("#ffe2d2"), Hex("#ffb8a6"), Hex("#b5e0d6"), Hex("#d9ccf2"), Hex("#ecd9b0"),
        };

        public static readonly Color[] RoofPaint =
        {
            Hex("#d9553f"), Hex("#b8432f"), Hex("#4f6bd8"), Hex("#3b4f8f"), Hex("#3f8a3a"), Hex("#6b4129"), Hex("#8a5ac9"),
            Hex("#e8c46a"), Hex("#5a5f6e"), Hex("#e98a3a"),
            // the sea's: coral, sea green, lilac, shell
            Hex("#f0755c"), Hex("#45b5b0"), Hex("#a98bd6"), Hex("#f6c6b0"),
        };

        public static Color Darken(Color c, float f) => c.Darkened(f);
        public static Color Lighten(Color c, float f) => c.Lightened(f);
    }
}
