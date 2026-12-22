// The screen of a mode that is not walking about (building on a lot, marking out plots): the same places in each. A plaque
// at the top with whose or what it is and the one way out, the action bar at the bottom with what the mouse and the keys do
// now (and what is wrong), the page down the left with what there is to pick or fill in (Fill, on a ModePage), a few buttons
// floating over the thing at hand (Quick), and the camera's keys at the bottom right till one knows them (F1 brings them
// back). What a mode has more, it adds itself (Watch: a panel the pointer can be over).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    /// <summary>A button that floats over the thing at hand.</summary>
    public readonly record struct QuickButton(string Icon, string Name, Action Do, bool Danger = false, bool On = false);

    public abstract partial class ModeFrame : Control
    {
        protected ActionBar Bar { get; private set; }
        /// <summary>The plaque's row: Title, then what the mode adds, then the way out.</summary>
        protected HBoxContainer Plaque { get; private set; }
        protected Label TitleL { get; private set; }
        protected Button DoneB { get; private set; }
        readonly List<Control> watched = new();
        PanelContainer top, keys, page, quick;
        VBoxContainer head, body, foot;
        ScrollContainer scroll;
        HBoxContainer quickRow;
        string quickSig;
        bool pageStale, toTop;
        double keysLeft;
        bool pinned;
        string said;
        double saidLeft;

        const double KeysShown = 14, SaidShown = 3.2;

        /// <summary>The way out's icon and words.</summary>
        protected virtual (string Icon, string Text) Out => ("check", Loc.T("Done"));
        protected abstract void Leave();
        /// <summary>Fills the page with how things are now; false: there is none now.</summary>
        protected abstract bool Fill(ModePage p);
        /// <summary>Where the page's left edge is.</summary>
        protected virtual float PageLeft => Hud.Margin;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Plaque = UiTheme.HBox(8);
            TitleL = UiTheme.Title("", 21);
            TitleL.VerticalAlignment = VerticalAlignment.Center;
            Plaque.AddChild(TitleL);
            Plaque.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
            var sb = UiTheme.Float(18, 10);
            sb.ContentMarginLeft = 18;
            sb.ContentMarginTop = sb.ContentMarginBottom = 7;
            top = Watch(UiTheme.Panel(Plaque, sb));
            AddChild(top);
            // the page: what is over it and under it stays, the rest scrolls
            var all = UiTheme.VBox(9);
            head = UiTheme.VBox(7);
            body = UiTheme.VBox(9);
            body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foot = UiTheme.VBox(7);
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            scroll.AddChild(body);
            foreach (var part in new Control[] { head, scroll, foot }) all.AddChild(part);
            page = Watch(UiTheme.Panel(all, UiTheme.Float(18, 14)));
            page.Visible = false;
            AddChild(page);
            quickRow = UiTheme.HBox(4);
            quick = Watch(UiTheme.Panel(quickRow, UiTheme.Float(14, 6)));
            quick.Visible = false;
            AddChild(quick);
            Bar = new ActionBar();
            AddChild(Bar);
            var col = UiTheme.VBox(5);
            col.MouseFilter = MouseFilterEnum.Ignore;
            keys = UiTheme.Panel(col, UiTheme.Box(UiTheme.Glass, UiTheme.Glass, 0, 14, 12, 0));
            keys.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(keys);
        }

        protected T Watch<T>(T panel) where T : Control { watched.Add(panel); return panel; }

        /// <summary>Is the pointer over one of the panels (so clicks there are not for the ground)?</summary>
        public bool PointerOverUi()
        {
            if (!Visible) return false;
            var p = GameInput.Pointer;
            foreach (var c in watched)
                if (IsInstanceValid(c) && c.IsVisibleInTree() && c.GetGlobalRect().HasPoint(p)) return true;
            return Bar.Visible && Bar.GetGlobalRect().HasPoint(p);
        }

        protected virtual void OpenFrame()
        {
            // (the world, and this with it, is made before the UI layer: it joins that the first time)
            if (GetParent() == null) UiRoot.Instance?.AddScreen(this);
            Visible = true;
            said = null;
            // (made anew each time: the language may have changed since)
            DoneB?.QueueFree();
            DoneB = UiTheme.Button(Out.Icon, Out.Text, Leave, UiTheme.ButtonLook.Main, 18, new Vector2(0, 40));
            Plaque.AddChild(DoneB);
            var col = (VBoxContainer)keys.GetChild(0);
            UiTheme.Clear(col);
            foreach (var (text, inputs) in CameraKeys()) col.AddChild(UiTheme.KeyHint(text, 14, Color.FromHtml("#fff6e0"), inputs));
            keys.ResetSize();
            keysLeft = KeysShown;
            pinned = false;
            NewPage();
        }

        public virtual void Close()
        {
            Visible = false;
            if (UiRoot.Instance != null) UiRoot.Instance.Hud.Taken = 0;
            if (GameWorld.Current?.Cam is { } cam) cam.Aside = 0;
        }

        protected virtual IEnumerable<(string Text, string[] Inputs)> CameraKeys()
        {
            yield return (Loc.T("Move the view"), new[] { GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right });
            yield return (Loc.T("Turn it"), new[] { "=" + Loc.T("Right-drag") });
            yield return (Loc.T("Closer, further"), new[] { "=" + Loc.T("Wheel") });
        }

        public void ToggleKeys()
        {
            pinned = !pinned && keysLeft <= 0;
            keysLeft = 0;
        }

        // ---- the page

        /// <summary>Draws the page again (at the end of this frame: a pick and the edit it makes ask for it both).</summary>
        public void RefreshPage() => pageStale = true;
        /// <summary>The page is another one: it begins at its top.</summary>
        protected void NewPage() { toTop = true; pageStale = true; }

        /// <summary>The page's right edge (or, without one, where it would begin).</summary>
        protected float PageRight => page.Visible ? page.Position.X + page.Size.X : PageLeft;

        void DrawPage()
        {
            pageStale = false;
            UiTheme.Clear(head); UiTheme.Clear(body); UiTheme.Clear(foot);
            page.Visible = Fill(new ModePage(head, body, foot, RefreshPage, () => toTop = true));
            if (!page.Visible) return;
            if (foot.GetChildCount() > 0) { var r = UiTheme.Rule(); foot.AddChild(r); foot.MoveChild(r, 0); }
            foot.Visible = foot.GetChildCount() > 0;
            scroll.Visible = body.GetChildCount() > 0;
        }

        /// <summary>Every frame: the page as it is now, as tall as what is on it, up to the screen's height: then it scrolls.</summary>
        protected void ShowPage()
        {
            if (pageStale) DrawPage();
            if (!page.Visible) return;
            float room = GetViewportRect().Size.Y - Hud.Margin * 2 - 28 - head.GetCombinedMinimumSize().Y - 9 - (foot.Visible ? foot.GetCombinedMinimumSize().Y + 9 : 0);
            float want = body.GetCombinedMinimumSize().Y;
            bool bar = want > room;
            var size = new Vector2(ModePage.Width + (bar ? 14 : 0), Mathf.Min(want, room));
            if (scroll.CustomMinimumSize != size) scroll.CustomMinimumSize = size;
            page.Position = new Vector2(PageLeft, Hud.Margin);
            page.ResetSize();
            if (toTop) { toTop = false; scroll.ScrollVertical = 0; }
        }

        // ---- the buttons over the thing at hand

        /// <summary>The buttons that float over a point of the world (null: none), between the page and right. about: what they
        /// are for (another thing's buttons are made anew, though they look the same).</summary>
        protected void ShowQuick(Vector3? at, Func<IEnumerable<QuickButton>> buttons, string about, float right)
        {
            var cam = GameWorld.Current.Cam.Camera;
            if (at is not Vector3 p || cam.IsPositionBehind(p)) { quick.Visible = false; return; }
            var list = buttons().ToList();
            string sig = string.Concat(list.Select(q => q.Icon + q.Name + q.On)) + about;
            if (sig != quickSig)
            {
                quickSig = sig;
                UiTheme.Clear(quickRow);
                foreach (var q in list)
                {
                    var b = UiTheme.IconButton(q.Icon, q.Name, q.Do, 38, q.On);
                    if (q.Danger) UiTheme.Look(b, UiTheme.ButtonLook.Danger, 10, 6);
                    quickRow.AddChild(b);
                }
                quick.ResetSize();
            }
            var vs = GetViewportRect().Size;
            var s = cam.UnprojectPosition(p) - new Vector2(quick.Size.X * 0.5f, quick.Size.Y + 10);
            float left = PageRight + 8, bottom = Bar.Visible ? Bar.Position.Y - 8 : vs.Y, top = Hud.Margin + 62;
            // (off the screen's edge it goes: what it is about is not in sight)
            quick.Visible = s.X > left - 120 && s.X < right + 60 && s.Y > -60 && s.Y < vs.Y;
            quick.Position = new Vector2(Mathf.Clamp(s.X, left, Mathf.Max(left, right - quick.Size.X)), Mathf.Clamp(s.Y, top, Mathf.Max(top, bottom - quick.Size.Y))).Round();
        }

        /// <summary>Says on the bar why something was not done, for a moment.</summary>
        public void Say(string why) { said = why; saidLeft = SaidShown; }

        /// <summary>Redraws the bar: what it is about, what can be done, what is wrong with the place pointed at. left, right:
        /// what of the screen's width is free for it.</summary>
        protected void DrawBar(string title, IReadOnlyList<PlayerAction> acts, string wrong, double dt, float left, float right)
        {
            if ((saidLeft -= dt) <= 0) said = null;
            Bar.Set(title, acts, null, said ?? wrong);
            if (Bar.Visible) Bar.Place(left, right);
            var vs = GetViewportRect().Size;
            // (in the middle of the window, or of what the page leaves of it)
            top.ResetSize();
            float least = left + top.Size.X * 0.5f, mid = Mathf.Clamp(vs.X * 0.5f, least, Mathf.Max(least, vs.X - Hud.Margin - top.Size.X * 0.5f));
            top.Position = new Vector2(Mathf.Round(mid - top.Size.X * 0.5f), Hud.Margin);
            // (as if the page were always there: the world does not slide as it comes and goes)
            GameWorld.Current.Cam.Aside = (PageLeft + ModePage.Width + 28f) * 0.5f;
            if (UiRoot.Instance != null) UiRoot.Instance.Hud.Taken = Bar.Visible ? vs.Y - Bar.Position.Y : 0;
            keysLeft -= dt;
            keys.Visible = pinned || keysLeft > 0;
            if (!keys.Visible) return;
            keys.Modulate = new Color(1, 1, 1, pinned ? 1f : (float)Math.Clamp(keysLeft / 0.8, 0, 1));
            keys.Position = new Vector2(vs.X - Hud.Margin - keys.Size.X, vs.Y - Hud.Margin - keys.Size.Y);
            // (a narrow window: over the bar)
            if (Bar.Visible && Bar.Position.X + Bar.Size.X > keys.Position.X - 6f) keys.Position = new Vector2(keys.Position.X, Bar.Position.Y - 8f - keys.Size.Y);
        }
    }
}
