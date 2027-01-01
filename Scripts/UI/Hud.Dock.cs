// The HUD's dock (bottom right): a round button for the wheel of deeds and one for every page of the game (ActionSlot.Page:
// the map, the journal, the bag...), its key on a cap under it, grey where there is nothing to open yet, a red dot with how
// many new things wait behind it. And the keys of moving about (bottom left): what the keys do in the present state, for a
// few seconds when it begins, and with F1 (or in the first seconds of a game) all of them, the pages' names too.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class Hud
    {
        /// <summary>How long the keys of a state show when it begins (s).</summary>
        const double MovesShown = 9;

        HBoxContainer dock;
        PanelContainer keysPanel;
        VBoxContainer keysCol;
        int? dockSig, keysSig, movesSig;
        double movesT;

        void BuildDock()
        {
            dock = UiTheme.HBox(8);
            dock.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(dock);
        }

        void UpdateDock(List<PlayerAction> acts, bool on)
        {
            dock.Visible = on;
            if (!on) return;
            var pages = Pick(acts, dockPages, static a => a.Slot == ActionSlot.Page);
            bool deeds = acts.Exists(static a => a.Slot == ActionSlot.Deed);
            int sig = PlayerAction.Sig(pages, (Expanded, deeds));
            if (sig != dockSig)
            {
                dockSig = sig;
                int n = 0;
                if (deeds) Put(n++, PlayerAction.Page(GameInput.CycleFocus, Loc.T("Actions"), "wheel", 0), () => wheel.Toggle());
                foreach (var a in pages) Put(n++, a, () => GameInput.Tap(a.Inputs[0]));
                while (dockSigs.Count > n) { dockSigs.RemoveAt(n); Drop(n); }
                dock.ResetSize();
            }
            var vs = GetViewportRect().Size;
            dock.Position = vs - dock.Size - new Vector2(Margin, Margin);
        }

        /// <summary>What each button shows. One with nothing new to it stays as it is: all ten made anew for one more new thing in the
        /// journal are a few hundred buffers in one frame.</summary>
        readonly List<int> dockSigs = new();
        readonly List<PlayerAction> one = new();

        void Put(int at, PlayerAction a, Action press)
        {
            one.Clear(); one.Add(a);
            int sig = PlayerAction.Sig(one, Expanded);
            if (at < dockSigs.Count) { if (dockSigs[at] == sig) return; Drop(at); dockSigs[at] = sig; }
            else dockSigs.Add(sig);
            var b = new DockButton(a, Expanded, press);
            dock.AddChild(b);
            dock.MoveChild(b, at);
        }

        void Drop(int at) { var old = dock.GetChild(at); dock.RemoveChild(old); old.QueueFree(); }

        /// <summary>A page's button: a disc with its icon, its key under it.</summary>
        sealed partial class DockButton : Control
        {
            const float Disc = 46f;

            public DockButton(PlayerAction a, bool named, Action press)
            {
                MouseFilter = MouseFilterEnum.Ignore;
                CustomMinimumSize = new Vector2(Disc + (named ? 14f : 0f), Disc + (named ? 30f : 12f));
                SizeFlagsVertical = SizeFlags.ShrinkEnd;
                float x = (CustomMinimumSize.X - Disc) * 0.5f;
                bool off = !a.Usable;
                var b = new Button
                {
                    Position = new Vector2(x, 0), Size = new Vector2(Disc, Disc), FocusMode = FocusModeEnum.None, IconAlignment = HorizontalAlignment.Center, ExpandIcon = true,
                    TooltipText = off ? $"{a.Label}\n{a.Blocked}" : a.Label,
                    Icon = Icons.Get(Icons.Has(a.Icon) ? a.Icon : "help", 28, off ? UiTheme.Mute : UiTheme.Ink),
                };
                b.Called(a.Label);
                var box = UiTheme.Box(new Color(UiTheme.Cream, off ? 0.7f : 0.96f), off ? UiTheme.Mute : UiTheme.Brown, 2, (int)Disc / 2, 8, 4);
                box.ContentMarginTop = 6; box.ContentMarginBottom = 9;
                var over = (StyleBoxFlat)box.Duplicate();
                over.BgColor = UiTheme.HoneyLight;
                foreach (var s in new[] { "normal", "disabled" }) b.AddThemeStyleboxOverride(s, box);
                foreach (var s in new[] { "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, over);
                b.Pressed += () => { if (!off) press(); else GameWorld.Current?.Toast(a.Blocked); };
                AddChild(b);

                var cap = UiTheme.KeyCap(a.Caps, 11, off);
                AddChild(cap);
                var cs = cap.GetCombinedMinimumSize();
                cap.Position = new Vector2(Mathf.Round(x + (Disc - cs.X) * 0.5f), Disc - 9f);
                if (a.News > 0)
                {
                    var n = UiTheme.Label(a.News > 9 ? "9+" : a.News.ToString(), 11, Colors.White);
                    n.AddThemeFontOverride("font", UiTheme.Bold);
                    n.HorizontalAlignment = HorizontalAlignment.Center;
                    var dot = UiTheme.Panel(n, UiTheme.Box(UiTheme.Accent, Colors.White, 2, 9, 4, 0));
                    ((StyleBoxFlat)dot.GetThemeStylebox("panel")).ContentMarginTop = ((StyleBoxFlat)dot.GetThemeStylebox("panel")).ContentMarginBottom = 0;
                    dot.MouseFilter = MouseFilterEnum.Ignore;
                    AddChild(dot);
                    dot.Position = new Vector2(x + Disc - 14f, -5f);
                }
                if (!named) return;
                var l = UiTheme.Label(a.Short ?? a.Label, 12, Colors.White, outline: true);
                l.HorizontalAlignment = HorizontalAlignment.Center;
                l.ClipText = false;
                l.MouseFilter = MouseFilterEnum.Ignore;
                l.Position = new Vector2(-20f, Disc + 12f);
                l.Size = new Vector2(CustomMinimumSize.X + 40f, 18f);
                AddChild(l);
            }
        }

        // ---- the keys of moving about

        /// <summary>The lines that are still to be put in.</summary>
        readonly Queue<PlayerAction> keysToCome = new();

        void BuildKeys()
        {
            keysCol = UiTheme.VBox(5);
            keysCol.MouseFilter = MouseFilterEnum.Ignore;
            // (dark glass, so the white words read over sunlit paving and snow alike)
            keysPanel = UiTheme.Panel(keysCol, UiTheme.Box(UiTheme.Glass, new Color(0, 0, 0, 0), 0, 14, 13, 0));
            keysPanel.MouseFilter = MouseFilterEnum.Ignore;
            keysPanel.Visible = false;
            AddChild(keysPanel);
        }

        void UpdateKeys(List<PlayerAction> acts, bool on, double dt)
        {
            Pick(acts, moves, static a => a.Inputs.Length > 0 && a.Slot == ActionSlot.Move);
            Pick(moves, brief, static a => !a.More);
            int now = PlayerAction.Sig(brief);
            if (on && now != movesSig) { movesSig = now; movesT = brief.Count == 0 ? 0 : MovesShown; }
            movesT -= dt;
            keysPanel.Visible = on && (Expanded || movesT > 0);
            if (!keysPanel.Visible) return;
            var shown = Expanded ? moves.Concat(acts.Where(a => a.Inputs.Length > 0 && a.Slot == ActionSlot.Global)).ToList() : brief;
            int sig = PlayerAction.Sig(shown, (Expanded, helpPinned));
            if (sig != keysSig)
            {
                keysSig = sig;
                UiTheme.Clear(keysCol);
                keysToCome.Clear();
                foreach (var a in shown) keysToCome.Enqueue(a);
                keysToCome.Enqueue(PlayerAction.Key(GameInput.ToggleHud, Expanded ? Loc.T("Hide the keys") : Loc.T("All keys"), ActionSlot.Global));
            }
            // (two lines a frame: every key's cap is some ten buffers on the card, and getting on a horse changes them all)
            if (keysToCome.Count > 0)
            {
                for (int i = 0; i < 2 && keysToCome.TryDequeue(out var a); i++) keysCol.AddChild(KeyLine(a));
                keysPanel.ResetSize();
            }
            float a1 = Expanded ? helpPinned ? 1f : (float)Math.Clamp(helpT / 0.8, 0, 1) : (float)Math.Clamp(movesT / 0.8, 0, 1);
            keysPanel.Modulate = new Color(1, 1, 1, a1);
            keysPanel.Position = new Vector2(Margin, GetViewportRect().Size.Y - Margin - keysPanel.Size.Y);
        }

        static Control KeyLine(PlayerAction a)
        {
            var h = UiTheme.KeyHint(a.Label, 14, Color.FromHtml("#fff6e0"), a.Inputs);
            if (!a.Usable) h.Modulate = new Color(1, 1, 1, 0.5f);
            return h;
        }
    }
}
