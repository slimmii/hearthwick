// The cozy look of every menu: cream parchment panels with soft brown borders and rounded corners, warm buttons.
// Helpers build the common widgets so screens stay short.
using System;
using Godot;

namespace Hearthwick.UI
{
    /// <summary>A screen that covers the game while it is open (the map, the journal, the Pets page): the HUD's keys hide
    /// under it.</summary>
    public interface IPage { }

    public static partial class UiTheme
    {
        public static readonly Color Cream = Color.FromHtml("#fbf3e0");
        public static readonly Color CreamDark = Color.FromHtml("#f1e2c2");
        public static readonly Color Brown = Color.FromHtml("#8a5a3b");
        public static readonly Color Ink = Color.FromHtml("#4a2f20");
        public static readonly Color Accent = Color.FromHtml("#d9553f");
        public static readonly Color Leaf = Color.FromHtml("#5fae4b");
        /// <summary>Greyed text: what cannot be done now.</summary>
        public static readonly Color Mute = Color.FromHtml("#a08a70");

        static FontVariation bold, italic;
        public static Font Bold => bold ??= new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.7f };
        public static Font Italic => italic ??= new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationTransform = new Transform2D(1, 0, 0.2f, 1, 0, 0) };

        static Theme theme;

        public static Theme Theme => theme ??= Make();

        public static StyleBoxFlat Box(Color bg, Color border, int borderW = 3, int radius = 14, int pad = 12, float shadow = 6)
        {
            var s = new StyleBoxFlat
            {
                BgColor = bg, BorderColor = border,
                BorderWidthLeft = borderW, BorderWidthRight = borderW, BorderWidthTop = borderW, BorderWidthBottom = borderW,
                CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
                ContentMarginLeft = pad, ContentMarginRight = pad, ContentMarginTop = pad * 0.75f, ContentMarginBottom = pad * 0.75f,
                ShadowColor = new Color(0.2f, 0.1f, 0.05f, 0.25f), ShadowSize = (int)shadow, ShadowOffset = new Vector2(0, shadow * 0.5f),
                AntiAliasing = true,
            };
            return s;
        }

        static Theme Make()
        {
            var t = new Theme();
            t.DefaultFontSize = 18;
            t.SetStylebox("panel", "PanelContainer", Box(Cream, Brown));
            t.SetStylebox("panel", "Panel", Box(Cream, Brown));
            var normal = Box(CreamDark, Color.FromHtml("#b98a5e"), 2, 10, 10, 3);
            var hover = Box(Color.FromHtml("#ffe9b8"), Brown, 2, 10, 10, 4);
            var pressed = Box(Color.FromHtml("#e8cf9e"), Brown, 2, 10, 10, 1);
            var disabled = Box(Color.FromHtml("#e9e0cf"), Color.FromHtml("#cbb9a0"), 2, 10, 10, 0);
            var focus = Box(new Color(0, 0, 0, 0), Accent, 2, 10, 10, 0);
            foreach (var type in new[] { "Button", "OptionButton", "CheckBox" })
            {
                t.SetStylebox("normal", type, normal);
                t.SetStylebox("hover", type, hover);
                t.SetStylebox("pressed", type, pressed);
                t.SetStylebox("disabled", type, disabled);
                t.SetStylebox("focus", type, focus);
                t.SetColor("font_color", type, Ink);
                t.SetColor("font_hover_color", type, Ink);
                t.SetColor("font_pressed_color", type, Ink);
                t.SetColor("font_focus_color", type, Ink);
                t.SetColor("font_disabled_color", type, Color.FromHtml("#a08a70"));
            }
            t.SetColor("font_color", "Label", Ink);
            t.SetColor("font_color", "LineEdit", Ink);
            t.SetStylebox("normal", "LineEdit", Box(Colors.White, Color.FromHtml("#b98a5e"), 2, 8, 8, 0));
            t.SetStylebox("focus", "LineEdit", Box(Colors.White, Accent, 2, 8, 8, 0));
            t.SetColor("caret_color", "LineEdit", Ink);
            t.SetStylebox("slider", "HSlider", Box(Color.FromHtml("#e3cfa8"), Color.FromHtml("#b98a5e"), 1, 6, 3, 0));
            t.SetStylebox("grabber_area", "HSlider", Box(Color.FromHtml("#d9a86a"), Brown, 1, 6, 3, 0));
            t.SetStylebox("grabber_area_highlight", "HSlider", Box(Color.FromHtml("#e8b878"), Brown, 1, 6, 3, 0));
            t.SetStylebox("panel", "TooltipPanel", Box(Cream, Brown, 2, 8, 8, 2));
            t.SetColor("font_color", "TooltipLabel", Ink);
            t.SetStylebox("tab_selected", "TabBar", Box(Cream, Brown, 2, 10, 10, 0));
            t.SetStylebox("tab_unselected", "TabBar", Box(CreamDark, Color.FromHtml("#b98a5e"), 2, 10, 10, 0));
            t.SetStylebox("tab_hovered", "TabBar", Box(Color.FromHtml("#ffe9b8"), Brown, 2, 10, 10, 0));
            t.SetColor("font_selected_color", "TabBar", Ink);
            t.SetColor("font_unselected_color", "TabBar", Color.FromHtml("#7a5a40"));
            t.SetColor("font_hovered_color", "TabBar", Ink);
            t.SetStylebox("panel", "PopupMenu", Box(Cream, Brown, 2, 8, 6, 2));
            t.SetColor("font_color", "PopupMenu", Ink);
            t.SetColor("font_hover_color", "PopupMenu", Ink);
            t.SetStylebox("hover", "PopupMenu", Box(Color.FromHtml("#ffe9b8"), Color.FromHtml("#ffe9b8"), 0, 6, 4, 0));
            t.SetStylebox("scroll", "VScrollBar", Box(Color.FromHtml("#efe0c0"), Color.FromHtml("#efe0c0"), 0, 6, 2, 0));
            t.SetStylebox("grabber", "VScrollBar", Box(Color.FromHtml("#c9a77a"), Color.FromHtml("#c9a77a"), 0, 6, 2, 0));
            t.SetStylebox("grabber_highlight", "VScrollBar", Box(Color.FromHtml("#b98a5e"), Color.FromHtml("#b98a5e"), 0, 6, 2, 0));
            return t;
        }

        // ---- widget helpers

        public static Label Label(string text, int size = 18, Color? color = null, bool outline = false)
        {
            var l = new Label { Text = text };
            l.AddThemeFontSizeOverride("font_size", size);
            if (color.HasValue) l.AddThemeColorOverride("font_color", color.Value);
            if (outline)
            {
                l.AddThemeColorOverride("font_outline_color", new Color(0.18f, 0.1f, 0.05f, 0.85f));
                l.AddThemeConstantOverride("outline_size", Math.Max(4, size / 4));
            }
            return l;
        }

        public static Button Button(string text, Action onPress, int size = 18, Vector2? min = null)
        {
            var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", size);
            if (min.HasValue) b.CustomMinimumSize = min.Value;
            if (onPress != null) b.Pressed += onPress;
            return b;
        }

        /// <summary>A small square colour button (swatches).</summary>
        public static Button Swatch(Color c, Action onPress, bool selected = false, int size = 30)
        {
            var b = new Button { CustomMinimumSize = new Vector2(size, size), FocusMode = Control.FocusModeEnum.None, TooltipText = "#" + c.ToHtml(false) };
            var sb = Box(c, selected ? Ink : c.Darkened(0.25f), selected ? 3 : 2, size / 2, 0, selected ? 3 : 1);
            b.AddThemeStyleboxOverride("normal", sb);
            b.AddThemeStyleboxOverride("hover", Box(c.Lightened(0.1f), Ink, 2, size / 2, 0, 3));
            b.AddThemeStyleboxOverride("pressed", sb);
            if (onPress != null) b.Pressed += onPress;
            return b;
        }

        /// <summary>A key cap: the key's name on a little cream key with a deeper bottom edge (the HUD's actions).</summary>
        public static PanelContainer KeyCap(string text, int size = 16, bool off = false)
        {
            var l = Label(text, size, off ? Mute : Ink);
            l.AddThemeFontOverride("font", Bold);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.VerticalAlignment = VerticalAlignment.Center;
            var sb = Box(off ? Color.FromHtml("#e9e0cf") : Color.FromHtml("#fdf6e4"), off ? Color.FromHtml("#cbb9a0") : Brown, 2, Math.Max(5, size / 2), 0, 0);
            sb.BorderWidthBottom = Math.Max(3, size / 4);
            sb.ContentMarginLeft = sb.ContentMarginRight = Mathf.Round(size * 0.42f);
            sb.ContentMarginTop = 0; sb.ContentMarginBottom = 0;
            var p = Panel(l, sb);
            p.CustomMinimumSize = new Vector2(Mathf.Round(size * 1.8f), Mathf.Round(size * 1.75f));
            p.MouseFilter = Control.MouseFilterEnum.Ignore;
            l.MouseFilter = Control.MouseFilterEnum.Ignore;
            return p;
        }

        public static PanelContainer Panel(Control content, StyleBox style = null)
        {
            var p = new PanelContainer();
            if (style != null) p.AddThemeStyleboxOverride("panel", style);
            p.AddChild(content);
            return p;
        }

        public static VBoxContainer VBox(int sep = 8) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", sep); return v; }
        public static HBoxContainer HBox(int sep = 8) { var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", sep); return h; }

        /// <summary>A full-width strip along the top or bottom of the screen that keeps its child centred (whatever its size).</summary>
        public static Control CenterStrip(Control child, bool top, float margin)
        {
            var strip = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            strip.SetAnchorsPreset(top ? Control.LayoutPreset.TopWide : Control.LayoutPreset.BottomWide);
            if (top) { strip.OffsetTop = margin; strip.OffsetBottom = margin; strip.GrowVertical = Control.GrowDirection.End; }
            else { strip.OffsetTop = -margin; strip.OffsetBottom = -margin; strip.GrowVertical = Control.GrowDirection.Begin; }
            strip.AddChild(child);
            return strip;
        }

        public static void Clear(Node n)
        {
            foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
        }
    }
}
