// The little map on a pet's page: a piece of the map's sheet round the pet and the player, the pet's paw, you as a red
// dot, a dashed line between and how far it is. Redrawn as they move.
using System;
using Godot;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Pets
{
    public sealed partial class PetMapInset : Control
    {
        public Node3D Pet;
        public Texture2D Sheet;

        (Node3D Pet, Texture2D Sheet, Vector3 Me, Vector3 It) drawn;
        double since;

        /// <summary>Drawn again when one of the two has moved on, a few times a second at most (its dashes are a mesh each to the renderer).</summary>
        public override void _Process(double delta)
        {
            since += delta;
            if (!IsVisibleInTree() || Pet == null || !IsInstanceValid(Pet) || Core.GameWorld.Current?.Player is not { } p) return;
            var me = (p.Riding ?? (Node3D)p).GlobalPosition;
            var it = Pet.GlobalPosition;
            bool other = drawn.Pet != Pet || drawn.Sheet != Sheet;
            if (!other && (since < 0.1 || drawn.Me.DistanceSquaredTo(me) + drawn.It.DistanceSquaredTo(it) < 0.04f)) return;
            since = 0;
            drawn = (Pet, Sheet, me, it);
            QueueRedraw();
        }

        public override void _Draw()
        {
            var w = Core.GameWorld.Current;
            if (Sheet == null || Pet == null || !IsInstanceValid(Pet) || w?.Player == null) return;
            var size = Size;
            var me = (w.Player.Riding ?? (Node3D)w.Player).GlobalPosition;
            var pet = Pet.GlobalPosition;
            // (metres a pixel of the sheet, and of this control: both in view with room round them, never closer than 160 m across)
            float sheetScale = 2 * WorldLayout.HalfSize / Sheet.GetWidth();
            var mid = new Vector2((me.X + pet.X) * 0.5f, (me.Z + pet.Z) * 0.5f);
            float span = MathF.Max(160f, MathF.Max(MathF.Abs(me.X - pet.X) * size.Y / size.X, MathF.Abs(me.Z - pet.Z)) * 1.6f);
            float metresPerPx = span / size.Y;
            var src = new Rect2(
                (mid.X - size.X * 0.5f * metresPerPx + WorldLayout.HalfSize) / sheetScale,
                (mid.Y - size.Y * 0.5f * metresPerPx - WorldLayout.MinZ) / sheetScale,
                size.X * metresPerPx / sheetScale, size.Y * metresPerPx / sheetScale);
            DrawRect(new Rect2(Vector2.Zero, size), UiTheme.Cream);
            DrawTextureRectRegion(Sheet, new Rect2(Vector2.Zero, size), src);
            Vector2 At(Vector3 p) => size * 0.5f + new Vector2(p.X - mid.X, p.Z - mid.Y) / metresPerPx;
            Vector2 a = At(me), b = At(pet);
            var font = GetThemeDefaultFont();
            float d = new Vector2(pet.X - me.X, pet.Z - me.Z).Length();
            if (d > 6f)
            {
                DrawDashedLine(a, b, UiTheme.Brown, 2f, 6f, true);
                string far = PetText.Distance(d);
                var fs = font.GetStringSize(far, HorizontalAlignment.Left, -1, 13);
                var at = (a + b) * 0.5f + new Vector2(-fs.X * 0.5f, -6f);
                DrawStringOutline(font, at, far, HorizontalAlignment.Left, -1, 13, 6, UiTheme.Cream);
                DrawString(font, at, far, HorizontalAlignment.Left, -1, 13, UiTheme.Ink);
            }
            DrawCircle(a, 7f, Colors.White);
            DrawCircle(a, 5.5f, UiTheme.Accent);
            DrawCircle(b, 11f, UiTheme.Cream);
            DrawArc(b, 11f, 0, Mathf.Tau, 32, UiTheme.Brown, 2f, true);
            DrawCircle(b + new Vector2(0, 2.6f), 3.6f, UiTheme.Brown);
            foreach (var toe in new[] { new Vector2(-4.3f, -1.7f), new Vector2(-1.5f, -4.5f), new Vector2(1.5f, -4.5f), new Vector2(4.3f, -1.7f) })
                DrawCircle(b + toe, 1.8f, UiTheme.Brown);
            DrawStringOutline(font, a + new Vector2(-10, 20), Loc.T("you"), HorizontalAlignment.Left, -1, 12, 5, UiTheme.Cream);
            DrawString(font, a + new Vector2(-10, 20), Loc.T("you"), HorizontalAlignment.Left, -1, 12, UiTheme.Ink);
        }
    }
}
