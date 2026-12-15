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

    /// <summary>A coin, drawn flat: for the purse and the prices.</summary>
    public sealed partial class CoinIcon : Control
    {
        static readonly Color Gold = Color.FromHtml("#f2c14e"), Rim = Color.FromHtml("#c98f2c"), Shine = Color.FromHtml("#ffe49a");
        public override void _Draw()
        {
            var c = Size * 0.5f;
            float r = Mathf.Min(Size.X, Size.Y) * 0.48f;
            DrawCircle(c, r, Rim, true, -1f, true);
            DrawCircle(c, r * 0.84f, Gold, true, -1f, true);
            DrawArc(c, r * 0.66f, Mathf.Pi * 1.05f, Mathf.Pi * 1.55f, 12, Shine, r * 0.13f, true);
            // the flower in its middle
            for (int k = 0; k < 5; k++) DrawCircle(c + Vector2.FromAngle(Mathf.Tau * k / 5f - Mathf.Pi / 2f) * r * 0.3f, r * 0.17f, Rim, true, -1f, true);
            DrawCircle(c, r * 0.14f, Gold, true, -1f, true);
        }
    }
}
