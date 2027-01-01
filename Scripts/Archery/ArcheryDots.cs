// The dots and the target of the archery range's pages as pictures: each is drawn once, from an svg, and is then one and the same texture wherever
// it stands. Painted in circles and arcs (as they were at first) every one was a few meshes to the renderer, and the score card some hundreds of
// buffers for every arrow shot.
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.UI;

namespace Hearthwick.Archery
{
    public static class ArcheryDots
    {
        /// <summary>A dot for no arrow yet, and for the next one of one's own; 0 is a miss, 1 to 5 the ring it hit.</summary>
        public const int None = -1, Next = -2;
        /// <summary>The whole target.</summary>
        const int Whole = 99;
        /// <summary>How many times larger than asked it is made (as Icons.Get does).</summary>
        const int Finer = 2;
        static readonly Dictionary<(int, int), Texture2D> made = new();

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string C(Color c) => "#" + c.ToHtml(false);
        static string Disc(float r, Color c) => $"<circle cx='50' cy='50' r='{N(r)}' fill='{C(c)}'/>";

        static string Drawing(int look)
        {
            var s = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='100' height='100' viewBox='0 0 100 100'>");
            if (look == Whole)
            {
                s.Append(Disc(49.5f, UiTheme.Ink));
                for (int i = 0; i < Target.Rings; i++) s.Append(Disc(47.5f * (Target.Rings - i) / Target.Rings, ArcheryMeshes.Rings[i]));
            }
            else if (look < 0) s.Append($"<circle cx='50' cy='50' r='36' fill='none' stroke='{C(look == Next ? UiTheme.Accent : UiTheme.Line)}' stroke-width='13'/>");
            else if (look == 0) s.Append($"<path d='M24 24L76 76M76 24L24 76' fill='none' stroke='{C(UiTheme.Mute)}' stroke-width='17' stroke-linecap='round'/>");
            else s.Append(Disc(48f, UiTheme.Ink)).Append(Disc(39f, ArcheryMeshes.Rings[look - 1]));
            return s.Append("</svg>").ToString();
        }

        static Texture2D Make(int look, int px)
        {
            if (made.TryGetValue((look, px), out var had)) return had;
            var img = new Image();
            return made[(look, px)] = img.LoadSvgFromString(Drawing(look), px * Finer / 100f) == Error.Ok ? ImageTexture.CreateFromImage(img) : null;
        }

        /// <summary>A dot for what an arrow was worth, for a square of px pixels.</summary>
        public static Texture2D Of(int look, int px) => Make(look, px);
        public static Texture2D Face(int px) => Make(Whole, px);
    }
}
