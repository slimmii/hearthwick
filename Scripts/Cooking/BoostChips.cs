// What the player's meals still do, on the screen: a row of small cards to the left of the plaque with the hour, one per boost: its
// icon, its stars and how long yet; in the last half minute the time turns red. Made anew only when the boosts change.
using System.Collections.Generic;
using Godot;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Cooking
{
    public sealed partial class BoostChips : HBoxContainer
    {
        public GameWorld World;
        readonly List<Label> clocks = new();
        int sig = -1;

        public static string IconOf(Boost b) => b switch
        {
            Boost.Walk => "boot", Boost.Swim => "swim", Boost.Fish => "fish", Boost.Breath => "bubbles", Boost.Climb => "peak", _ => "arm",
        };

        /// <summary>A boost's icon and what it does in words (0 stars: from the weakest to the strongest dish).</summary>
        public static Control Line(Boost b, int stars, float width, int size)
        {
            var row = UiTheme.HBox(8);
            row.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(UiTheme.Icon(IconOf(b), size + 8));
            var l = UiTheme.Wrapped(stars > 0 ? Meals.Does(b, stars) : Meals.Does(b), width - size - 18, size, UiTheme.Ink);
            l.AddThemeFontOverride("font", UiTheme.Bold);
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(l);
            return row;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddThemeConstantOverride("separation", 6);
        }

        /// <summary>Beside the plaque, growing to the left (once it is on the screen: a screen is laid over all of it).</summary>
        public void Place()
        {
            SetAnchorsPreset(LayoutPreset.TopRight);
            GrowHorizontal = GrowDirection.Begin;
            OffsetRight = OffsetLeft = -Hud.Margin - Hud.PlaqueW - 8f;
            OffsetTop = OffsetBottom = Hud.Margin;
        }

        public override void _Process(double delta)
        {
            var hud = UiRoot.Instance?.Hud;
            var all = World?.Player?.Meals?.All;
            Visible = hud != null && all is { Count: > 0 } && World.Mode == GameMode.Play && hud.ShowHud && !hud.PageOpen();
            if (!Visible) return;
            int now = all.Count;
            foreach (var r in all) now = now * 31 + (int)r.Boost * 8 + r.Stars;
            if (now != sig) { sig = now; Make(all); }
            for (int i = 0; i < all.Count; i++)
            {
                string text = CookingFeature.Clock(all[i].Left);
                if (clocks[i].Text == text) continue;
                clocks[i].Text = text;
                clocks[i].AddThemeColorOverride("font_color", all[i].Left < 30 ? UiTheme.Accent : UiTheme.Ink);
            }
        }

        void Make(IReadOnlyList<Running> all)
        {
            UiTheme.Clear(this);
            clocks.Clear();
            foreach (var r in all)
            {
                var row = UiTheme.HBox(6);
                row.AddChild(UiTheme.Icon(IconOf(r.Boost), 24));
                var col = UiTheme.VBox(-1);
                col.Alignment = AlignmentMode.Center;
                var t = UiTheme.Title("", 15);
                t.CustomMinimumSize = new Vector2(42, 0);
                col.AddChild(t);
                col.AddChild(new StarsRow(r.Stars, 11f));
                row.AddChild(col);
                var p = UiTheme.Panel(row, UiTheme.Float(13, 8));
                p.MouseFilter = MouseFilterEnum.Ignore;
                p.TooltipText = Loc.T(Meals.Called(r.Boost));
                AddChild(p);
                clocks.Add(t);
            }
        }
    }
}
