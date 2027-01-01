// Pictures of the things in the bag, for the pages that show them (the bag's, the traders'): each stands in a little
// world of its own and turns round slowly, drawn only while its picture can be seen.
using System.Collections.Generic;
using Godot;
using Hearthwick.Pets;
using Hearthwick.UI;

namespace Hearthwick.Bags
{
    public sealed partial class BagPictures : Node
    {
        readonly Dictionary<string, (SubViewport View, Node3D Turn)> views = new();

        public override void _Process(double delta)
        {
            foreach (var (_, turn) in views.Values) turn.RotateY((float)delta * 0.9f);
        }

        public bool Has(string id) => views.ContainsKey(id);

        public Texture2D Of(string id)
        {
            if (views.TryGetValue(id, out var had)) return had.View.GetTexture();
            var v = new SubViewport
            {
                OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(420, 420), Msaa3D = Viewport.Msaa.Msaa4X,
                RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
            };
            AddChild(v);
            PetPortraits.Light(v, UiTheme.Cream, clear: true);
            var turn = new Node3D();
            v.AddChild(turn);
            if (BagArt.Make(id) is Node3D model) turn.AddChild(model);
            float h = BagArt.Height(id);
            var at = new Vector3(0, h * 0.5f, 0);
            var cam = new Camera3D { Fov = 30f, Current = true, Near = 0.01f };
            v.AddChild(cam);
            cam.Position = at + new Vector3(0f, 0.35f, -1f).Normalized() * h * BagArt.Away(id);
            cam.LookAt(at, Vector3.Up);
            views[id] = (v, turn);
            return v.GetTexture();
        }
    }

    /// <summary>A coin, drawn flat: for the purse and the prices. It is one picture for all of its size: painted in circles each was some thirty
    /// meshes to the renderer, and a page has one to a row.</summary>
    public sealed partial class CoinIcon : Control
    {
        const string Gold = "#f2c14e", Rim = "#c98f2c", Shine = "#ffe49a";
        /// <summary>How many times larger than asked it is made (as Icons.Get does).</summary>
        const int Finer = 2;
        static readonly Dictionary<int, Texture2D> made = new();
        static string drawing;

        static Texture2D Of(int px)
        {
            if (made.TryGetValue(px, out var had)) return had;
            if (drawing == null)
            {
                static string N(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                static string Disc(Vector2 at, float r, string c) => $"<circle cx='{N(at.X)}' cy='{N(at.Y)}' r='{N(r)}' fill='{c}'/>";
                const float r = 48f;
                var c = new Vector2(50f, 50f);
                Vector2 a = c + Vector2.FromAngle(Mathf.Pi * 1.05f) * r * 0.66f, b = c + Vector2.FromAngle(Mathf.Pi * 1.55f) * r * 0.66f;
                var svg = new System.Text.StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='100' height='100' viewBox='0 0 100 100'>");
                svg.Append(Disc(c, r, Rim)).Append(Disc(c, r * 0.84f, Gold));
                svg.Append($"<path d='M{N(a.X)} {N(a.Y)}A{N(r * 0.66f)} {N(r * 0.66f)} 0 0 1 {N(b.X)} {N(b.Y)}' fill='none' stroke='{Shine}' stroke-width='{N(r * 0.13f)}'/>");
                // the flower in its middle
                for (int k = 0; k < 5; k++) svg.Append(Disc(c + Vector2.FromAngle(Mathf.Tau * k / 5f - Mathf.Pi / 2f) * r * 0.3f, r * 0.17f, Rim));
                drawing = svg.Append(Disc(c, r * 0.14f, Gold)).Append("</svg>").ToString();
            }
            var img = new Image();
            return made[px] = img.LoadSvgFromString(drawing, px * Finer / 100f) == Error.Ok ? ImageTexture.CreateFromImage(img) : null;
        }

        public override void _Draw()
        {
            float side = Mathf.Min(Size.X, Size.Y);
            if (side >= 1f && Of(Mathf.CeilToInt(side)) is Texture2D t) DrawTextureRect(t, new Rect2((Size - new Vector2(side, side)) * 0.5f, side, side), false);
        }
    }
}
