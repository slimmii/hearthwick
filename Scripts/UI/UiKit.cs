// The pieces every screen is put together from (the rest of UiTheme): icons and icon buttons, the one main button of a
// screen, choices side by side, headings, rules, lines saying what a key does, cards with a picture. A screen uses these
// and no style boxes of its own, so what means the same looks the same everywhere: honey is chosen, green is the main way
// on, red takes away, grey cannot be done now.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public static partial class UiTheme
    {
        /// <summary>What is chosen (a tool, a card, a choice), what the pointer is on, a thin rule, the soft edge of a button, the
        /// main button's green and its edge, and the dark glass of what floats on the world without a panel.</summary>
        public static readonly Color Honey = Color.FromHtml("#ffd98a"), HoneyLight = Color.FromHtml("#ffe9b8"), Line = Color.FromHtml("#e2cfa9"),
            Edge = Color.FromHtml("#b98a5e"), Main = Color.FromHtml("#6aa84f"), MainEdge = Color.FromHtml("#3f7432"), Glass = new(0.16f, 0.09f, 0.05f, 0.62f);

        /// <summary>The panel of what floats on the world: a HUD bar, build mode's panels.</summary>
        public static StyleBoxFlat Float(int radius = 18, int pad = 12) => Box(new Color(Cream, 0.97f), Brown, 2, radius, pad, 6);

        /// <summary>A widget's name for the MCP (ui_list, ui_click) where its text does not say it: an icon button, a card.</summary>
        public static T Called<T>(this T c, string name) where T : Control { c.SetMeta("called", name); return c; }

        // ---- icons

        public static TextureRect Icon(string id, int size = 22, Color? color = null)
        {
            return new TextureRect
            {
                Texture = Icons.Get(id, size, color ?? Brown), CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
        }

        /// <summary>A square button with an icon (its name is the tooltip).</summary>
        public static Button IconButton(string icon, string name, Action onPress, int size = 40, bool on = false, string hint = null)
        {
            var b = new Button
            {
                Icon = Icons.Get(icon, size * 6 / 10, Ink), CustomMinimumSize = new Vector2(size, size), FocusMode = Control.FocusModeEnum.None,
                IconAlignment = HorizontalAlignment.Center, ExpandIcon = true, TooltipText = hint == null ? name : name + "\n" + hint,
            };
            b.Called(name);
            Look(b, on ? ButtonLook.On : ButtonLook.Plain, size / 4, 6);
            if (onPress != null) b.Pressed += onPress;
            return b;
        }

        // ---- how buttons look

        public enum ButtonLook { Plain, On, Main, Quiet, Danger }

        static readonly string[] fonts = { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" };

        /// <summary>Dresses a button: Plain, On (chosen), Main (the way on: one to a screen), Quiet (no box till the pointer is on
        /// it), Danger (takes something away).</summary>
        public static void Look(Button b, ButtonLook look, int radius = 10, int pad = 10)
        {
            var (bg, hover, edge, text) = look switch
            {
                ButtonLook.On => (Honey, Honey.Lightened(0.15f), Brown, Ink),
                ButtonLook.Main => (Main, Main.Lightened(0.12f), MainEdge, Color.FromHtml("#fffbef")),
                ButtonLook.Quiet => (new Color(CreamDark, 0f), HoneyLight, new Color(Edge, 0f), Ink),
                ButtonLook.Danger => (Color.FromHtml("#f6d9cd"), Color.FromHtml("#f3b8a6"), Accent, Color.FromHtml("#8c2f20")),
                _ => (CreamDark, HoneyLight, Edge, Ink),
            };
            int w = look is ButtonLook.On or ButtonLook.Main ? 2 : look == ButtonLook.Quiet ? 0 : 1;
            var normal = Box(bg, edge, w, radius, pad, look == ButtonLook.Main ? 3 : 0);
            // (a button has a lower edge a little thicker: something to press)
            if (look is ButtonLook.Plain or ButtonLook.Main or ButtonLook.Danger) normal.BorderWidthBottom = w + 2;
            var over = (StyleBoxFlat)normal.Duplicate();
            over.BgColor = hover; over.BorderColor = look == ButtonLook.Quiet ? hover : look == ButtonLook.Main ? edge : Brown;
            var down = (StyleBoxFlat)over.Duplicate();
            down.BgColor = hover.Darkened(0.08f); down.ShadowSize = 0;
            var off = Box(look == ButtonLook.Quiet ? new Color(1, 1, 1, 0) : Color.FromHtml("#ece3d0"), Color.FromHtml("#d5c6ab"), look == ButtonLook.Quiet ? 0 : 1, radius, pad, 0);
            b.AddThemeStyleboxOverride("normal", normal);
            b.AddThemeStyleboxOverride("hover", over);
            b.AddThemeStyleboxOverride("pressed", down);
            b.AddThemeStyleboxOverride("hover_pressed", down);
            b.AddThemeStyleboxOverride("disabled", off);
            foreach (var f in fonts) b.AddThemeColorOverride(f, text);
            b.AddThemeColorOverride("icon_disabled_color", new Color(1, 1, 1, 0.35f));
        }

        /// <summary>A button with an icon before its text, dressed.</summary>
        public static Button Button(string icon, string text, Action onPress, ButtonLook look = ButtonLook.Plain, int size = 18, Vector2? min = null)
        {
            var b = Button(text, onPress, size, min);
            Look(b, look, 12, 12);
            if (Icons.Has(icon))
            {
                b.Icon = Icons.Get(icon, size + 4, look == ButtonLook.Main ? Color.FromHtml("#fffbef") : look == ButtonLook.Danger ? Color.FromHtml("#8c2f20") : Brown);
                b.AddThemeConstantOverride("icon_max_width", size + 4);
                b.AddThemeConstantOverride("h_separation", 8);
            }
            if (look == ButtonLook.Main) b.AddThemeFontOverride("font", Bold);
            return b;
        }

        /// <summary>Choices side by side, the one in force in honey.</summary>
        public static HBoxContainer Choices(int size, params (string Text, bool On, Action Pick)[] choices)
        {
            var row = HBox(4);
            foreach (var (text, on, pick) in choices)
            {
                var b = Button(text, pick, size);
                Look(b, on ? ButtonLook.On : ButtonLook.Plain, 9, 9);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.ClipText = false;
                row.AddChild(b);
            }
            return row;
        }

        // ---- text and rules

        /// <summary>A small heading over a part of a panel.</summary>
        public static Label Section(string text)
        {
            var l = Label(text, 14, Brown);
            l.AddThemeFontOverride("font", Bold);
            return l;
        }

        public static Label Title(string text, int size = 24)
        {
            var l = Label(text, size, Ink);
            l.AddThemeFontOverride("font", Bold);
            return l;
        }

        /// <summary>Text that wraps at a width.</summary>
        public static Label Wrapped(string text, float width, int size = 15, Color? color = null)
        {
            var l = Label(text, size, color ?? Brown);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            // (exactly that wide from the start, or its height is first guessed for another width and what holds it jumps)
            l.CustomMinimumSize = l.Size = new Vector2(width, 0);
            l.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            return l;
        }

        public static ColorRect Rule(bool upright = false) => new()
        {
            Color = Line, CustomMinimumSize = upright ? new Vector2(2, 0) : new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        /// <summary>What a key does: its caps, then the words.</summary>
        public static HBoxContainer KeyHint(string text, int size, Color? color, params string[] inputs)
        {
            var h = HBox(5);
            h.MouseFilter = Control.MouseFilterEnum.Ignore;
            foreach (var i in inputs) h.AddChild(KeyCap(PlayerAction.CapText(i), size - 1));
            var l = Label(text, size, color ?? Ink);
            l.AddThemeFontOverride("font", Bold);
            h.AddChild(l);
            return h;
        }

        // ---- cards: a picture with a name under it

        /// <summary>A picture in a frame of its own (not a card). whole: all of it, however wide the frame; else it fills the frame.</summary>
        public static Control Framed(Texture2D t, float size, bool whole = false)
        {
            var pic = new TextureRect { Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = whole ? TextureRect.StretchModeEnum.KeepAspectCentered : TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore };
            var p = Panel(pic, Box(CreamDark, Line, 1, 12, 2, 0));
            p.CustomMinimumSize = new Vector2(size, size);
            p.ClipContents = true;
            return p;
        }

        /// <summary>A card to pick: a picture (or an icon) with its name under it. small: a second line, in brown.</summary>
        public static Button Card(string name, Texture2D picture, bool on, Action onPress, Vector2 size, string small = null, string hint = null, Color? back = null)
        {
            var b = new Button { CustomMinimumSize = size, FocusMode = Control.FocusModeEnum.None, TooltipText = hint ?? "", ClipContents = true };
            b.Called(name);
            Look(b, on ? ButtonLook.On : ButtonLook.Plain, 12, 4);
            var col = VBox(0);
            col.MouseFilter = Control.MouseFilterEnum.Ignore;
            col.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            col.OffsetLeft = col.OffsetTop = 5; col.OffsetRight = -5; col.OffsetBottom = -6;
            var pic = new TextureRect
            {
                Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Picture",
            };
            if (back is Color bc)
            {
                var framed = Panel(pic, Box(bc, bc, 0, 8, 0, 0));
                framed.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
                framed.MouseFilter = Control.MouseFilterEnum.Ignore;
                framed.ClipChildren = CanvasItem.ClipChildrenMode.AndDraw;
                col.AddChild(framed);
            }
            else col.AddChild(pic);
            var l = Label(name, 13, Ink);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            l.AddThemeConstantOverride("line_spacing", -3);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.MaxLinesVisible = 2;
            // (a label that wraps and trims asks for one line only: room for two where it needs them)
            float wide = ThemeDB.FallbackFont.GetStringSize(name, HorizontalAlignment.Left, -1, 13).X;
            if (wide > size.X - 14) l.CustomMinimumSize = new Vector2(0, 33);
            l.MouseFilter = Control.MouseFilterEnum.Ignore;
            col.AddChild(l);
            if (small != null)
            {
                var s = Label(small, 11, Brown);
                s.HorizontalAlignment = HorizontalAlignment.Center;
                s.ClipText = true;
                s.MouseFilter = Control.MouseFilterEnum.Ignore;
                col.AddChild(s);
            }
            b.AddChild(col);
            if (onPress != null) b.Pressed += onPress;
            return b;
        }

        /// <summary>Something one can do, as a tile: its icon, its name, its key in the corner; grey, with why, when not now.</summary>
        public static Button ActionTile(PlayerAction a, Vector2 size, int px, Action onPress)
        {
            bool off = !a.Usable;
            var b = new Button { CustomMinimumSize = size, FocusMode = Control.FocusModeEnum.None, TooltipText = off ? a.Blocked : "", Disabled = off };
            b.Called(a.Label);
            Look(b, ButtonLook.Plain, 12, 4);
            var col = VBox(3);
            col.MouseFilter = Control.MouseFilterEnum.Ignore;
            col.Alignment = BoxContainer.AlignmentMode.Center;
            col.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            col.OffsetLeft = 8; col.OffsetRight = -8; col.OffsetTop = 6; col.OffsetBottom = -6;
            col.AddChild(Icon(Icons.Has(a.Icon) ? a.Icon : "help", px, off ? Mute : Brown));
            var l = Label(a.Label, 15, off ? Mute : Ink);
            l.AddThemeFontOverride("font", Bold);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.AddThemeConstantOverride("line_spacing", -4);
            l.Size = l.CustomMinimumSize = new Vector2(size.X - 16, 0);
            l.MouseFilter = Control.MouseFilterEnum.Ignore;
            col.AddChild(l);
            b.AddChild(col);
            var cap = KeyCap(a.Caps, 12, off);
            cap.MouseFilter = Control.MouseFilterEnum.Ignore;
            cap.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            cap.GrowHorizontal = Control.GrowDirection.Begin;
            cap.OffsetRight = -7; cap.OffsetLeft = -7; cap.OffsetTop = 6;
            b.AddChild(cap);
            if (a.News > 0)
            {
                var n = Label(a.News > 9 ? "9+" : a.News.ToString(), 12, Colors.White);
                n.AddThemeFontOverride("font", Bold);
                n.HorizontalAlignment = HorizontalAlignment.Center;
                var box = Box(Accent, Colors.White, 2, 10, 5, 0);
                box.ContentMarginTop = box.ContentMarginBottom = 0;
                var dot = Panel(n, box);
                dot.MouseFilter = Control.MouseFilterEnum.Ignore;
                dot.Position = new Vector2(7, 6);
                b.AddChild(dot);
            }
            if (onPress != null) b.Pressed += onPress;
            return b;
        }
    }
}
