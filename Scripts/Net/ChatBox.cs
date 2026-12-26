// The chat, bottom left: the last lines said, on the world, each fading after a while; and once open (Enter while playing
// with others) all that was said since one joined, to scroll back through, over the line to type in. The mouse wheel
// scrolls it wherever the pointer is on the world (it comes up in the middle of the screen, not on the chat), Page Up and
// Down and the arrows do too. It keeps to the newest line until one scrolls back; from then on it stays where one reads,
// and a button says how many lines came in and goes down to them. What villagers, traders and the like answer the player
// (Speech.ToYou) is in it too, in a softer colour: only in this game, nothing of it is sent.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Net
{
    public sealed partial class ChatBox : Control
    {
        /// <summary>How many lines are kept, how far over the bottom of the screen the chat ends (the HUD's keys are under
        /// it), and what the open chat has besides the lines.</summary>
        const int Kept = 400;
        const float Over = 250, Wide = 460, Rest = 124;

        /// <summary>What the folk who live here say to one: on the chat's paper, and on the world.</summary>
        static readonly Color Folk = Color.FromHtml("#8a705a"), FolkLight = Color.FromHtml("#dccbb0");

        VBoxContainer lines;
        RichTextLabel history;
        Label title, hint;
        Button newest;
        LineEdit input;
        PanelContainer panel;
        /// <summary>All that was said (name null: news from the server, in this game's language).</summary>
        readonly List<(string Name, string Text, bool Folk)> said = new();
        /// <summary>At the newest line, and staying there as more come in; else how many came in since.</summary>
        bool atEnd = true;
        int missed;
        public bool IsOpen => panel.Visible;
        ulong closedFrame;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(4);
            col.SetAnchorsPreset(LayoutPreset.BottomLeft);
            col.GrowVertical = GrowDirection.Begin;
            col.Position = new Vector2(18, -Over);
            col.CustomMinimumSize = new Vector2(Wide, 0);
            col.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(col);
            lines = UiTheme.VBox(2);
            lines.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(lines);

            var box = UiTheme.VBox(6);
            var head = UiTheme.HBox(8);
            head.AddChild(UiTheme.Icon("chat", 18));
            head.AddChild(title = UiTheme.Section("Chat"));
            hint = UiTheme.Label("", 13, UiTheme.Mute);
            hint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            hint.HorizontalAlignment = HorizontalAlignment.Right;
            head.AddChild(hint);
            box.AddChild(head);

            history = new RichTextLabel { BbcodeEnabled = false, FocusMode = FocusModeEnum.None, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            history.AddThemeColorOverride("default_color", UiTheme.Ink);
            history.AddThemeFontSizeOverride("normal_font_size", 17);
            history.AddThemeConstantOverride("paragraph_separation", 3);
            var bar = history.GetVScrollBar();
            bar.CustomMinimumSize = new Vector2(12, 0);
            // (more to scroll: down with it, unless one is reading further up)
            bar.Changed += Keep;
            // (dragged or clicked, not moved by the text being laid out anew: once the bar itself has heard of it)
            bar.GuiInput += e => { if (e is InputEventMouseButton or InputEventMouseMotion { ButtonMask: not 0 }) Callable.From(Scrolled).CallDeferred(); };
            box.AddChild(history);

            newest = UiTheme.Button("down", "", ToEnd, UiTheme.ButtonLook.On, 15);
            newest.SetAnchorsPreset(LayoutPreset.CenterBottom);
            newest.GrowHorizontal = GrowDirection.Both;
            newest.GrowVertical = GrowDirection.Begin;
            newest.OffsetTop = newest.OffsetBottom = -4;
            newest.Visible = false;
            history.AddChild(newest);

            input = new LineEdit { CustomMinimumSize = new Vector2(0, 38), MaxLength = ChatText.Max };
            input.AddThemeFontSizeOverride("font_size", 18);
            input.AddThemeColorOverride("font_placeholder_color", UiTheme.Mute);
            input.TextSubmitted += Submit;
            input.GuiInput += Keys;
            box.AddChild(input);
            panel = UiTheme.Panel(box, UiTheme.Float(14, 10));
            panel.Visible = false;
            col.AddChild(panel);
        }

        // ---- open and shut

        /// <summary>Opens the chat with its line to type in (not in the same frame the last line was sent: that Enter is not
        /// a new one).</summary>
        public void Open()
        {
            if (IsOpen || Engine.GetProcessFrames() == closedFrame) return;
            title.Text = Loc.T("Chat");
            hint.Text = Loc.T("Scroll back: mouse wheel or Page Up");
            input.PlaceholderText = Loc.T("Say something (Enter sends, Esc closes)");
            input.Text = "";
            // (a large interface on a small screen leaves less room)
            history.CustomMinimumSize = new Vector2(Wide - 20, Mathf.Clamp(Size.Y - Over - Rest, 90, 300));
            lines.Visible = false;
            panel.Visible = true;
            ToEnd();
            input.GrabFocus();
            GameInput.Typing = true;
            GameInput.SetPointerLock(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.Visible = false;
            lines.Visible = true;
            input.ReleaseFocus();
            GameInput.Typing = false;
            closedFrame = Engine.GetProcessFrames();
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
        }

        void Submit(string text)
        {
            NetFeature.Instance?.Say(text);
            Close();
        }

        public void Clear()
        {
            Close();
            UiTheme.Clear(lines);
            said.Clear();
            history.Clear();
            ToEnd();
        }

        // ---- scrolling

        const float Row = 26;   // a line of text, about

        void Keys(InputEvent e)
        {
            if (e is not InputEventKey { Pressed: true } k) return;
            float page = Mathf.Max(Row, history.Size.Y - 2 * Row);
            switch (k.Keycode)
            {
                case Key.Escape: Close(); break;
                case Key.Pageup: Scroll(-page); break;
                case Key.Pagedown: Scroll(page); break;
                case Key.Up: Scroll(-2 * Row); break;
                case Key.Down: Scroll(2 * Row); break;
                default: return;
            }
            input.AcceptEvent();
        }

        public override void _Input(InputEvent e)
        {
            if (!IsOpen || !IsVisibleInTree() || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } mb) return;
            // (something else with a wheel of its own under the pointer, a trade's pockets, keeps it)
            var on = GetViewport().GuiGetHoveredControl();
            if (on != null && on != panel && !panel.IsAncestorOf(on)) return;
            Scroll((mb.ButtonIndex == MouseButton.WheelUp ? -3 : 3) * Row * (mb.Factor > 0 ? mb.Factor : 1f));
            GetViewport().SetInputAsHandled();
        }

        void Scroll(float by)
        {
            history.GetVScrollBar().Value += by;
            Scrolled();
        }

        /// <summary>Stays at the newest line as the text grows (it is laid out only when it is drawn, so also a frame later).</summary>
        void Keep()
        {
            var bar = history.GetVScrollBar();
            if (atEnd && bar.Value < bar.MaxValue - bar.Page) bar.Value = bar.MaxValue;
        }

        public override void _Process(double delta) { if (IsOpen) Keep(); }

        void ToEnd()
        {
            atEnd = true;
            missed = 0;
            Keep();
            ShowNewest();
        }

        void Scrolled()
        {
            var bar = history.GetVScrollBar();
            atEnd = bar.Value >= bar.MaxValue - bar.Page - 4;
            if (atEnd) missed = 0;
            ShowNewest();
        }

        void ShowNewest()
        {
            newest.Visible = !atEnd;
            if (!atEnd) newest.Text = missed == 0 ? Loc.T("To the newest") : missed == 1 ? Loc.T("1 new line") : Loc.F("{0} new lines", missed);
        }

        // ---- what is said

        /// <summary>A line said (name: null for news from the server; folk: by somebody who lives here, in a softer colour): kept in the chat, and shown on the world for a while.</summary>
        public void Add(string name, string text, bool folk = false)
        {
            // (news from the server comes in English: shown in this game's language)
            if (name == null) text = NetText.Shown(text);
            said.Add((name, text, folk));
            // (the oldest go a good many at once, and not while one is reading back, or the text would move under their eyes)
            if (said.Count > Kept * 5 / 4 && atEnd || said.Count > Kept * 4)
            {
                said.RemoveRange(0, said.Count - Kept);
                history.Clear();
                for (int i = 0; i < said.Count; i++) Write(said[i], i == 0);
            }
            else Write(said[^1], said.Count == 1);
            if (!atEnd) { missed++; ShowNewest(); }

            var l = UiTheme.Label(name == null ? text : $"{name}: {text}", 17, name == null ? new Color("#ffe9b8") : folk ? FolkLight : Colors.White);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            // (exactly that wide from the start: Fits asks how high it is)
            // (on glass, no wider than its words: pale letters get lost on snow and paving)
            var glass = UiTheme.Box(UiTheme.Glass, new Color(0, 0, 0, 0), 0, 9, 9, 0);
            glass.ContentMarginTop = glass.ContentMarginBottom = 1;
            l.AddThemeStyleboxOverride("normal", glass);
            float words = l.GetThemeFont("font").GetStringSize(l.Text, fontSize: 17).X + 22;
            l.CustomMinimumSize = l.Size = new Vector2(Mathf.Min(words, Wide - 20), 0);
            l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            l.MouseFilter = MouseFilterEnum.Ignore;
            lines.AddChild(l);
            var tw = l.CreateTween();
            tw.TweenInterval(Math.Clamp(8 + text.Length / 15.0, 12, 30));
            tw.TweenProperty(l, "modulate:a", 0.0, 1.5);
            tw.TweenCallback(Callable.From(l.QueueFree));
            while (lines.GetChildCount() > 1 && !Fits()) { var old = lines.GetChild(0); lines.RemoveChild(old); old.QueueFree(); }
        }

        /// <summary>Whether the lines on the world are few and short enough not to cover it.</summary>
        bool Fits()
        {
            if (lines.GetChildCount() > 7) return false;
            float high = 0;
            foreach (var c in lines.GetChildren()) high += ((Control)c).GetCombinedMinimumSize().Y + 2;
            return high <= Mathf.Clamp(Size.Y - Over - 100, 120, 330);
        }

        /// <summary>Adds a line to the open chat's text: who says it in bold (oneself in green), news from the server greyed,
        /// what the folk who live here say softer than what players do.</summary>
        void Write((string Name, string Text, bool Folk) line, bool first)
        {
            var (name, text, folk) = line;
            if (!first) history.Newline();
            if (name == null) { history.PushColor(UiTheme.Mute); history.AddText(text); history.Pop(); return; }
            history.PushFont(UiTheme.Bold, 17);
            history.PushColor(folk ? Folk : name == NetFeature.Instance?.MyName ? UiTheme.MainEdge : UiTheme.Brown);
            history.AddText(name + ": ");
            history.Pop();
            history.Pop();
            if (folk) history.PushColor(Folk);
            history.AddText(text);
            if (folk) history.Pop();
        }
    }
}
