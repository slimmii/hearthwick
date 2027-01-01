// The wheel of deeds: what one can do about anywhere (ActionSlot.Deed: whistle for the horse, light a fire, wave, roll a
// snowball...), in a ring round the middle of the window, each with its icon and its own key. Hold Tab and point: letting go
// does what the pointer is towards. Or tap Tab (when there is nothing to go round with it), or click the dock's button, and
// click; Esc, Tab or a click beside it closes it. What cannot be done now is grey, and pointing at it says why. A feature's
// new deed is on the wheel by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class ActionWheel : Control
    {
        const float Item = 78f;

        List<PlayerAction> deeds = new();
        readonly List<Button> buttons = new();
        int? sig;
        /// <summary>Open, and open only as long as the key is held.</summary>
        public bool Open => Visible;
        bool held;
        int picked = -1;
        double shown;
        Vector2 from;
        VBoxContainer middle;
        Label name, why;
        /// <summary>The disc and the tip that points at what is picked: drawn once, then only moved.</summary>
        MinimapPiece disc, tip;
        float drawn;

        /// <summary>The deeds on it now, and the one pointed at (for the MCP).</summary>
        public IReadOnlyList<PlayerAction> Deeds => deeds;
        public string Picked => picked >= 0 && picked < deeds.Count ? deeds[picked].Label : null;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            ZIndex = 20;
            AddChild(disc = new MinimapPiece { Paint = PaintDisc });
            AddChild(tip = new MinimapPiece { Paint = ci => ci.DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(10f, 12f), new Vector2(-10f, 12f) }, UiTheme.Brown) });
            middle = UiTheme.VBox(0);
            middle.Alignment = BoxContainer.AlignmentMode.Center;
            middle.MouseFilter = MouseFilterEnum.Ignore;
            name = UiTheme.Title("", 18);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            why = UiTheme.Label("", 13, UiTheme.Brown);
            why.HorizontalAlignment = HorizontalAlignment.Center;
            why.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            middle.AddChild(name);
            middle.AddChild(why);
            AddChild(middle);
        }

        public void Toggle() { if (Open) Close(); else Start(false); }

        void Start(bool byHolding)
        {
            if (deeds.Count == 0) return;
            held = byHolding;
            Visible = true;
            picked = -1;
            shown = 0;
            from = GameInput.Pointer;
            GameInput.SetPointerLock(false);
        }

        public void Close()
        {
            if (!Visible) return;
            Visible = false;
            if (GameWorld.Current is { Mode: GameMode.Play } w) GameInput.SetPointerLock(w.Cam.MouseLook);
        }

        /// <summary>Asked by the HUD every frame, with everything the player can do.</summary>
        public void Tick(List<PlayerAction> acts, bool on, double dt)
        {
            if (!on) { Close(); return; }
            deeds.Clear();
            foreach (var a in acts) if (a.Slot == ActionSlot.Deed && a.Inputs.Length > 0) deeds.Add(a);
            if (deeds.Count == 0) { Close(); return; }
            if (!Open)
            {
                if (GameInput.CycleHeld >= GameInput.HoldTime) Start(true);
                else if (GameInput.CycleTapped && (GameWorld.Current?.InReach.Count ?? 0) <= 1) Start(false);
                if (!Open) return;
            }
            else if (held && GameInput.CycleHeld == 0)
            {
                int k = picked;
                Close();
                Do(k);
                return;
            }
            else if (!held && GameInput.CycleTapped) { Close(); return; }
            // (a deed's own key does it as ever)
            if (deeds.Any(a => GameInput.JustPressed(a.Inputs[0]))) { Close(); return; }
            shown += dt;
            Layout();
            Point();
            Behind();
        }

        /// <summary>From the middle to an item, wide enough for all of them to stand side by side.</summary>
        float Ring => Math.Max(132f, deeds.Count * (Item + 16f) / Mathf.Tau);

        Vector2 Middle => new(Size.X * 0.5f, Size.Y * 0.46f);

        Vector2 Way(int i) => Vector2.FromAngle(Mathf.Tau * i / deeds.Count - Mathf.Pi * 0.5f);

        void Layout()
        {
            int now = PlayerAction.Sig(deeds);
            if (now != sig)
            {
                sig = now;
                foreach (var b in buttons) b.QueueFree();
                buttons.Clear();
                for (int i = 0; i < deeds.Count; i++) buttons.Add(Make(deeds[i], i));
            }
            // (it opens out from the middle)
            float grow = Mathf.Ease(Mathf.Clamp((float)shown / 0.14f, 0f, 1f), 0.4f);
            for (int i = 0; i < buttons.Count; i++)
            {
                bool on = i == picked;
                var b = buttons[i];
                b.PivotOffset = new Vector2(Item, Item) * 0.5f;
                b.Scale = Vector2.One * (on ? 1.12f : 1f) * grow;
                b.Position = (Middle + Way(i) * Ring * grow - new Vector2(Item, Item) * 0.5f).Round();
            }
            Modulate = new Color(1, 1, 1, grow);
        }

        Button Make(PlayerAction a, int i)
        {
            bool off = !a.Usable;
            var b = new Button
            {
                Size = new Vector2(Item, Item), CustomMinimumSize = new Vector2(Item, Item), FocusMode = FocusModeEnum.None,
                Icon = Icons.Get(Icons.Has(a.Icon) ? a.Icon : "help", 38, off ? UiTheme.Mute : UiTheme.Ink), IconAlignment = HorizontalAlignment.Center, ExpandIcon = true,
                MouseFilter = MouseFilterEnum.Pass,
            };
            b.Called(a.Label);
            var box = UiTheme.Box(off ? Color.FromHtml("#ece3d0") : UiTheme.Cream, off ? UiTheme.Mute : UiTheme.Brown, 2, (int)Item / 2, 18, 5);
            box.ContentMarginTop = 12; box.ContentMarginBottom = 18;
            var over = (StyleBoxFlat)box.Duplicate();
            over.BgColor = off ? box.BgColor : UiTheme.Honey;
            b.SetMeta("plain", box); b.SetMeta("over", over);
            foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, box);
            b.Pressed += () => { Close(); Do(i); };
            var cap = UiTheme.KeyCap(a.Caps, 13, off);
            b.AddChild(cap);
            var cs = cap.GetCombinedMinimumSize();
            cap.Position = new Vector2((Item - cs.X) * 0.5f, Item - cs.Y * 0.62f);
            AddChild(b);
            return b;
        }

        /// <summary>Which one the pointer is towards (none while it is still in the middle).</summary>
        void Point()
        {
            var at = GameInput.Pointer - Middle;
            int was = picked;
            // (held, the pointer may be anywhere when it opens: it is the way it is moved that counts)
            if (held)
            {
                var moved = GameInput.Pointer - from;
                if (at.Length() > Ring + Item && moved.Length() > 24f) at = moved.Normalized() * Ring;
                else if (moved.Length() < 12f) at = Vector2.Zero;
            }
            picked = -1;
            if (at.Length() > 46f && at.Length() < Ring + Item * 1.4f || held && at.Length() > 46f)
            {
                float best = float.MinValue;
                for (int i = 0; i < deeds.Count; i++)
                {
                    float d = Way(i).Dot(at.Normalized());
                    if (d > best) { best = d; picked = i; }
                }
            }
            if (picked != was)
                for (int i = 0; i < buttons.Count; i++)
                    foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" })
                        buttons[i].AddThemeStyleboxOverride(s, (StyleBox)(GodotObject)buttons[i].GetMeta(i == picked ? "over" : "plain"));
            if (picked >= 0)
            {
                name.Text = deeds[picked].Label;
                why.Text = deeds[picked].Blocked ?? "";
            }
            else { name.Text = Loc.T("Actions"); why.Text = held ? Loc.T("point, and let go") : Loc.T("click one, or press its key"); }
            why.Visible = why.Text.Length > 0;
            var size = new Vector2(2f * (Ring - Item * 0.5f) - 18f, 90f);
            middle.Size = size;
            middle.Position = Middle - size * 0.5f;
        }

        void Do(int i)
        {
            if (i < 0 || i >= deeds.Count) return;
            var a = deeds[i];
            if (a.Usable) GameInput.Tap(a.Inputs[0]);
            else if (a.Blocked.Length > 0) GameWorld.Current?.Toast(a.Blocked);
        }

        /// <summary>What lies behind the buttons, round its own middle (drawn when it is another size).</summary>
        void PaintDisc(MinimapPiece ci)
        {
            ci.DrawCircle(Vector2.Zero, drawn + Item * 0.5f + 14f, new Color(0.16f, 0.09f, 0.05f, 0.45f), true, -1f, true);
            ci.DrawCircle(Vector2.Zero, drawn - Item * 0.5f - 4f, new Color(UiTheme.Cream, 0.97f), true, -1f, true);
            ci.DrawArc(Vector2.Zero, drawn - Item * 0.5f - 4f, 0, Mathf.Tau, 72, UiTheme.Brown, 2f, true);
        }

        void Behind()
        {
            if (drawn != Ring) { drawn = Ring; disc.QueueRedraw(); }
            disc.Position = Middle;
            tip.Visible = picked >= 0;
            if (picked >= 0) tip.Transform = MinimapPiece.Toward(Way(picked), Middle + Way(picked) * (drawn - Item * 0.5f + 7f));
        }

        public override void _GuiInput(InputEvent e)
        {
            // (a click beside the wheel closes it; towards one, it is that one)
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || held) return;
            int k = picked;
            Close();
            Do(k);
            AcceptEvent();
        }

        public override void _Input(InputEvent e)
        {
            if (!Visible || !e.IsActionPressed(Names.Of(GameInput.Cancel)) || e.IsEcho()) return;
            Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
