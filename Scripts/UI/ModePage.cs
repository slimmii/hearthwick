// The page of a mode (ModeFrame): the panel down the left, as build mode's tool in hand fills it (BuildTool.Page) or plot
// mode with the plot at hand: headings, cards with pictures, choices side by side, chips, colours, a field, buttons, notes.
// A pick on it changes something and the page is drawn again, so whoever fills it only says how things are. What comes after
// Foot stays in sight below while the rest scrolls.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed class ModePage
    {
        /// <summary>The width of what is on it (canvas units).</summary>
        public const float Width = 316;
        readonly VBoxContainer head, body, foot;
        VBoxContainer into;
        readonly Action again;
        readonly Action top;

        public ModePage(VBoxContainer head, VBoxContainer body, VBoxContainer foot, Action again, Action top)
        {
            this.head = head; this.body = into = body; this.foot = foot; this.again = again; this.top = top;
        }

        /// <summary>What the page is, over what scrolls, with a line on what to do.</summary>
        public void Title(string text, string hint = null)
        {
            head.AddChild(UiTheme.Title(text, 21));
            if (hint != null) head.AddChild(UiTheme.Wrapped(hint, Width, 14));
        }

        /// <summary>Something of the mode's own over the title (build mode's tabs).</summary>
        public void Over(Control c) => head.AddChild(c);

        /// <summary>What follows is pinned under the page.</summary>
        public void Foot() => into = foot;
        /// <summary>Back up to the page's top (another shelf).</summary>
        public void Top() => top();

        public void Add(Control c) => into.AddChild(c);

        public void Section(string text) => Add(UiTheme.Section(text));

        public void Note(string text, bool warn = false)
        {
            if (warn) { Check(false, text); return; }
            Add(UiTheme.Wrapped(text, Width, 13));
        }

        /// <summary>A line with a tick, or with a warning's sign.</summary>
        public void Check(bool ok, string text)
        {
            var h = UiTheme.HBox(7);
            var i = UiTheme.Icon(ok ? "check" : "warning", 18, ok ? UiTheme.MainEdge : UiTheme.Accent);
            i.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            h.AddChild(i);
            h.AddChild(UiTheme.Wrapped(text, Width - 26, 14, ok ? UiTheme.Brown : UiTheme.Ink));
            Add(h);
        }

        public Button Button(string icon, string text, Action press, string hint = null, UiTheme.ButtonLook look = UiTheme.ButtonLook.Plain, bool enabled = true)
        {
            var b = UiTheme.Button(icon, text, () => { press(); again(); }, look, 16, new Vector2(0, 38));
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Disabled = !enabled;
            if (hint != null) b.TooltipText = Folded(hint);
            Add(b);
            return b;
        }

        /// <summary>A tooltip does not wrap by itself.</summary>
        static string Folded(string s)
        {
            var lines = new List<string> { "" };
            foreach (var w in s.Split(' '))
            {
                if (lines[^1].Length > 0 && lines[^1].Length + w.Length > 52) lines.Add("");
                lines[^1] += (lines[^1].Length > 0 ? " " : "") + w;
            }
            return string.Join("\n", lines);
        }

        /// <summary>A button beside a field or a line: only its icon.</summary>
        public Button Side(string icon, string name, Action press) => UiTheme.IconButton(icon, name, () => { press(); again(); }, 38);

        /// <summary>A name to type, with small buttons beside it. done: Enter in the field.</summary>
        public LineEdit Field(string text, Action<string> changed, Action done = null, int max = 28, params Control[] beside)
        {
            var row = UiTheme.HBox(6);
            var e = new LineEdit { Text = text, MaxLength = max, SelectAllOnFocus = true, CustomMinimumSize = new Vector2(0, 38), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            e.AddThemeFontSizeOverride("font_size", 17);
            e.TextChanged += t => changed(t);
            e.TextSubmitted += t => { changed(t); e.ReleaseFocus(); done?.Invoke(); };
            row.AddChild(e);
            foreach (var b in beside) row.AddChild(b);
            Add(row);
            return e;
        }

        /// <summary>Something with its number or word at the other end of the line.</summary>
        public void Fact(string icon, string text, string value)
        {
            var h = UiTheme.HBox(8);
            h.AddChild(UiTheme.Icon(icon, 18));
            var l = UiTheme.Label(text, 15, UiTheme.Brown);
            l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            h.AddChild(l);
            h.AddChild(UiTheme.Label(value, 15, UiTheme.Ink));
            Add(h);
        }

        /// <summary>A line to pick: an icon, a name, and something small at its end.</summary>
        public void Row(string icon, string name, string small, bool on, Action pick)
        {
            var b = UiTheme.Button(icon, name, () => { pick(); again(); }, on ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 15, new Vector2(Width, 38));
            b.Alignment = HorizontalAlignment.Left;
            b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            var l = UiTheme.Label(small, 13, UiTheme.Brown);
            l.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterRight);
            l.GrowHorizontal = Control.GrowDirection.Begin;
            l.GrowVertical = Control.GrowDirection.Both;
            l.OffsetRight = -12;
            l.MouseFilter = Control.MouseFilterEnum.Ignore;
            b.AddChild(l);
            Add(b);
        }

        public void Choices(params (string Text, bool On, Action Pick)[] choices) =>
            Add(UiTheme.Choices(15, choices.Select(c => (c.Text, c.On, (Action)(() => { c.Pick(); again(); }))).ToArray()));

        /// <summary>Little buttons with an icon, as many to a row as fit: the shelves.</summary>
        public void Chips(IEnumerable<(string Icon, string Text, bool On, Action Pick)> chips)
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 4);
            flow.AddThemeConstantOverride("v_separation", 4);
            foreach (var (icon, text, on, pick) in chips)
            {
                var b = UiTheme.Button(icon, text, () => { pick(); again(); }, on ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 13);
                UiTheme.Look(b, on ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 9, 7);
                b.AddThemeConstantOverride("h_separation", 5);
                flow.AddChild(b);
            }
            Add(flow);
        }

        /// <summary>A picture by itself, wide.</summary>
        public void Picture(Texture2D picture)
        {
            var f = UiTheme.Framed(picture, 118, whole: true);
            f.CustomMinimumSize = new Vector2(Width, 118);
            Add(f);
        }

        public CardGrid Cards(int columns)
        {
            var g = new GridContainer { Columns = columns };
            g.AddThemeConstantOverride("h_separation", 6);
            g.AddThemeConstantOverride("v_separation", 6);
            Add(g);
            float w = Mathf.Floor((Width - 6 * (columns - 1)) / columns);
            return new CardGrid(g, new Vector2(w, columns >= 3 ? 104 : 126), again);
        }

        /// <summary>A grid of cards with a picture and a name.</summary>
        public readonly record struct CardGrid(GridContainer Grid, Vector2 Size, Action Again)
        {
            public void Card(string name, Texture2D picture, bool on, Action pick, string hint = null, string small = null)
            {
                var again = Again;
                Grid.AddChild(UiTheme.Card(name, picture, on, () => { pick(); again(); }, small == null ? Size : Size + new Vector2(0, 14), small, hint));
            }
        }

        /// <summary>A palette. own: the first one is no colour but the thing's own (-1), called that.</summary>
        public void Swatches(Color[] palette, int selected, Action<int> pick, string own = null)
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 5);
            flow.AddThemeConstantOverride("v_separation", 5);
            void Pick(int i) { pick(i); again(); }
            if (own != null)
            {
                var d = UiTheme.IconButton("close", own, () => Pick(-1), 28, selected < 0);
                UiTheme.Look(d, selected < 0 ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 14, 5);
                flow.AddChild(d);
            }
            for (int i = 0; i < palette.Length; i++)
            {
                int k = i;
                flow.AddChild(UiTheme.Swatch(palette[i], () => Pick(k), selected == i, 28).Called(Loc.T("Colour") + " " + (i + 1)));
            }
            Add(flow);
        }
    }
}
