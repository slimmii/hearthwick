// A bar of actions: what can be done here and now, each a chip with its key and a few words, under a ribbon with the name of
// what it is about. The HUD has one in play (Hud.Bar.cs), build and plot mode have theirs: everywhere the same place, bottom
// centre, and the same look. What cannot be done now is grey, with why. A chip can be clicked, and held: it is its key. (A
// chip for the mouse, "=Click", only tells.)
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class ActionBar : VBoxContainer
    {
        PanelContainer panel, ribbon;
        HBoxContainer row, ribbonRow;
        StyleBoxFlat box, band;
        int? sig;

        public ActionBar()
        {
            // (the ribbon lies half over the panel's top edge)
            AddThemeConstantOverride("separation", -13);
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
            ribbonRow = UiTheme.HBox(9);
            ribbonRow.MouseFilter = MouseFilterEnum.Ignore;
            band = UiTheme.Box(UiTheme.Brown, UiTheme.Ink, 0, 15, 15, 2);
            band.ContentMarginTop = 2; band.ContentMarginBottom = 3;
            ribbon = UiTheme.Panel(ribbonRow, band);
            ribbon.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            ribbon.MouseFilter = MouseFilterEnum.Ignore;
            ribbon.CustomMinimumSize = new Vector2(0, 30);
            ribbon.ZIndex = 1;
            AddChild(ribbon);
            row = UiTheme.HBox(4);
            row.MouseFilter = MouseFilterEnum.Ignore;
            row.Alignment = AlignmentMode.Center;
            box = UiTheme.Float(18, 8);
            box.ContentMarginBottom = 7;
            panel = UiTheme.Panel(row, box);
            panel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            panel.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(panel);
        }

        /// <summary>What the bar says: the name on the ribbon (null: none), the actions (those with the Note slot are words on the
        /// ribbon), "2/3" when the cycle key goes round more of them, and something that is wrong (the ribbon turns red with
        /// it).</summary>
        public void Set(string title, IReadOnlyList<PlayerAction> items, string cycle = null, string wrong = null)
        {
            Visible = items.Count > 0 || wrong != null;
            int now = PlayerAction.Sig(items, (title, cycle, wrong));
            if (now == sig) return;
            sig = now;
            UiTheme.Clear(row);
            UiTheme.Clear(ribbonRow);
            var cream = UiTheme.Cream;
            var notes = items.Where(a => a.Slot == ActionSlot.Note).Select(a => a.Label).ToList();
            if (wrong != null) { ribbonRow.AddChild(UiTheme.Icon("warning", 18, cream)); ribbonRow.AddChild(Bold(UiTheme.Label(wrong, 15, cream))); }
            else
            {
                if (title != null) ribbonRow.AddChild(Bold(UiTheme.Label(title, 17, cream)));
                if (notes.Count > 0) ribbonRow.AddChild(UiTheme.Label((title != null ? "·  " : "") + string.Join("   ·   ", notes), 15, title == null ? cream : UiTheme.CreamDark));
                if (cycle != null)
                {
                    ribbonRow.AddChild(UiTheme.Label(cycle, 14, UiTheme.CreamDark));
                    ribbonRow.AddChild(UiTheme.KeyCap(PlayerAction.CapText(GameInput.CycleFocus), 11));
                }
            }
            band.BgColor = wrong != null ? Color.FromHtml("#b8432f") : UiTheme.Brown;
            ribbon.Visible = ribbonRow.GetChildCount() > 0;
            var chips = items.Where(a => a.Inputs.Length > 0).ToList();
            bool split = false;
            foreach (var a in chips)
            {
                // (a thin line between what the thing in focus offers and what the situation does)
                if (!split && a.Slot == ActionSlot.Context && row.GetChildCount() > 0)
                {
                    var rule = UiTheme.Rule(upright: true);
                    rule.SizeFlagsVertical = SizeFlags.ExpandFill;
                    row.AddChild(rule);
                }
                if (a.Slot == ActionSlot.Context) split = true;
                bool named = title != null && a.Slot == ActionSlot.Focus && (a.About == null || title.StartsWith(a.About, StringComparison.Ordinal));
                row.AddChild(new ActionChip(a, named));
            }
            panel.Visible = chips.Count > 0;
            box.ContentMarginTop = ribbon.Visible ? 14 : 6;
        }

        /// <summary>Puts the bar at the bottom of its window, in the middle of what lies between left and right.</summary>
        public Vector2 Place(float left, float right)
        {
            ResetSize();
            var vs = GetViewportRect().Size;
            float mid = Mathf.Clamp(vs.X * 0.5f, left + Size.X * 0.5f, Mathf.Max(left + Size.X * 0.5f, right - Size.X * 0.5f));
            return Position = new Vector2(Mathf.Round(mid - Size.X * 0.5f), vs.Y - Hud.Margin - Size.Y);
        }

        static Label Bold(Label l) { l.AddThemeFontOverride("font", UiTheme.Bold); return l; }

        /// <summary>An action as a button: its key and what it does. Pressed and held it is the key pressed and held.</summary>
        sealed partial class ActionChip : Button
        {
            readonly string key;
            bool down;

            public ActionChip(PlayerAction a, bool named)
            {
                key = a.Inputs[0];
                bool mouse = key.StartsWith('=');
                FocusMode = FocusModeEnum.None;
                this.Called(a.Label);
                Disabled = !a.Usable;
                if (mouse) MouseFilter = MouseFilterEnum.Ignore;
                UiTheme.Look(this, UiTheme.ButtonLook.Quiet, 11, 0);
                var h = UiTheme.HBox(7);
                h.MouseFilter = MouseFilterEnum.Ignore;
                foreach (var i in a.Inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 15, Disabled));
                var words = UiTheme.VBox(-4);
                words.Alignment = AlignmentMode.Center;
                words.MouseFilter = MouseFilterEnum.Ignore;
                words.AddChild(Bold(UiTheme.Label(named && a.Short != null ? a.Short : a.Label, 18, Disabled ? UiTheme.Mute : UiTheme.Ink)));
                if (Disabled && a.Blocked.Length > 0)
                {
                    var why = UiTheme.Label(a.Blocked, 13, UiTheme.Mute);
                    why.AddThemeFontOverride("font", UiTheme.Italic);
                    words.AddChild(why);
                }
                h.AddChild(words);
                var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
                foreach (var (side, by) in new[] { ("left", 9), ("right", 11), ("top", 4), ("bottom", 4) }) pad.AddThemeConstantOverride("margin_" + side, by);
                pad.AddChild(h);
                pad.SetAnchorsPreset(LayoutPreset.FullRect);
                AddChild(pad);
                // (as large as what is in it, which is only known once it has the theme)
                Ready += () => CustomMinimumSize = pad.GetCombinedMinimumSize();
                if (mouse) return;
                ButtonDown += () => { down = true; GameInput.Send(key, true); };
                ButtonUp += LetGo;
                // (pressed without a pointer: the MCP's ui_click)
                Pressed += () => { if (!down) GameInput.Tap(key); };
            }

            void LetGo()
            {
                if (!down) return;
                GameInput.Send(key, false);
                Callable.From(() => down = false).CallDeferred();
            }

            public override void _ExitTree() => LetGo();
        }
    }
}
