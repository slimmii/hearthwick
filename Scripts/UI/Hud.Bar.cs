// The HUD's action bar (bottom centre, UI/ActionBar.cs) and the marker over the thing in focus. The bar's ribbon says what the
// thing is ("Biscuit"; with Tab, the next one in reach) or where a ride goes, and under it stands what can be done with it and
// what the situation offers.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class Hud
    {
        ActionBar bar;
        Control marker;
        Label markerCapText;
        readonly List<Control> dots = new();

        void BuildBar() => AddChild(bar = new ActionBar { Name = "Bar" });

        static bool InBar(PlayerAction a) => a.Slot is ActionSlot.Focus or ActionSlot.Context or ActionSlot.Note && !a.More;

        void UpdateBar(GameWorld w, List<PlayerAction> acts)
        {
            var items = Pick(acts, inBar, static a => InBar(a));
            string title = null;
            if (w.Focus != null && items.Exists(static a => a.Slot == ActionSlot.Focus)) try { title = w.Focus.InteractTitle; } catch (Exception) { }
            int n = w.InReach.Count;
            bar.Set(title, items, n > 1 && w.Focus != null && items.Count > 0 ? $"{w.InReach.ToList().IndexOf(w.Focus) + 1}/{n}" : null);
            if (!bar.Visible) return;
            float right = GetViewportRect().Size.X - Margin;
            var at = bar.Place(keysPanel.Visible ? keysPanel.Position.X + keysPanel.Size.X + 12f : Margin, right);
            // (over the dock where it is so wide that it reaches it)
            if (dock.Visible && at.X + bar.Size.X > dock.Position.X - 12f) bar.Position = new Vector2(at.X, dock.Position.Y - 10f - bar.Size.Y);
        }

        // ---- the marker over the thing in focus

        void BuildMarker()
        {
            var col = UiTheme.VBox(0);
            col.Alignment = BoxContainer.AlignmentMode.Center;
            col.MouseFilter = MouseFilterEnum.Ignore;
            var cap = UiTheme.KeyCap("E", 17);
            markerCapText = cap.GetChild<Label>(0);
            cap.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            col.AddChild(cap);
            col.AddChild(new MarkerTip { CustomMinimumSize = new Vector2(16, 9), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            marker = col;
            marker.Visible = false;
            AddChild(marker);
        }

        void UpdateMarker(GameWorld w, bool on)
        {
            var cam = w.Cam?.Camera;
            // (riding, what is in focus is getting off or out: nothing to point at)
            on = on && w.Player.Riding == null;
            var f = on ? w.Focus : null;
            bool shown = false;
            if (f != null && cam != null)
            {
                var p = w.Player.GlobalPosition;
                var ip = f.InteractPoint;
                // (things whose point is the player themselves: getting off, winding in a line, getting up)
                if (new Vector2(ip.X - p.X, ip.Z - p.Z).Length() > 0.6f && At(cam, f.MarkerPoint, out var sp))
                {
                    markerCapText.Text = PlayerAction.CapText(GameInput.Interact);
                    marker.ResetSize();
                    float bob = (float)Math.Sin(time * 3.2) * 3f;
                    marker.Position = new Vector2(Mathf.Round(sp.X - marker.Size.X * 0.5f), Mathf.Round(sp.Y - marker.Size.Y + bob));
                    shown = true;
                }
            }
            marker.Visible = shown;
            int k = 0;
            if (on && cam != null)
                foreach (var it in w.InReach)
                {
                    if (it == f || !At(cam, it.MarkerPoint, out var sp)) continue;
                    if (k == dots.Count) dots.Add(MakeDot());
                    var d = dots[k++];
                    d.Visible = true;
                    d.Position = sp - d.Size * 0.5f;
                }
            for (; k < dots.Count; k++) dots[k].Visible = false;
        }

        static bool At(Camera3D cam, Vector3 p, out Vector2 sp)
        {
            sp = default;
            if (cam.IsPositionBehind(p)) return false;
            sp = cam.UnprojectPosition(p);
            return true;
        }

        Control MakeDot()
        {
            var d = new Panel { CustomMinimumSize = new Vector2(14, 14), Size = new Vector2(14, 14), MouseFilter = MouseFilterEnum.Ignore };
            d.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(UiTheme.Cream, 0.9f), UiTheme.Brown, 2, 7, 0, 2));
            AddChild(d);
            MoveChild(d, 0);
            return d;
        }

        sealed partial class MarkerTip : Control
        {
            public override void _Draw()
            {
                var s = Size;
                DrawColoredPolygon(new[] { new Vector2(0, -1), new Vector2(s.X, -1), new Vector2(s.X * 0.5f, s.Y) }, UiTheme.Brown);
            }
        }
    }
}
