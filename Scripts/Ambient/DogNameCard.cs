// The little card that asks what a dog one just tamed is to be called (DogsFeature.OfferName; the pause menu offers it
// again for one's own dogs). The name it came with is filled in: Enter or "Call it ..." gives it the typed name,
// Esc or "Keep ..." leaves it as it is. While it is open the keys type (GameInput.Typing) and the pointer is free.
// From the pause menu it also tells the dog to stay or to come along, and lets it go into the wild ("Let go...", which
// asks once more before it does; DogsFeature.Commands.cs).
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Ambient
{
    public sealed partial class DogNameCard : Control
    {
        Label title;
        LineEdit edit;
        Button keep, call, stay, free;
        HBoxContainer more;
        Action<string> done;
        Action onStay, onFree;
        bool sure;
        /// <summary>The dog it is open for (null: closed).</summary>
        public Dog Dog { get; private set; }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(12);
            col.CustomMinimumSize = new Vector2(420, 0);
            title = UiTheme.Label("", 24);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(title);
            edit = new LineEdit { MaxLength = DogsFeature.MaxName, SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = Loc.T("A name") };
            edit.AddThemeFontSizeOverride("font_size", 22);
            edit.TextSubmitted += t => Finish(t);
            edit.TextChanged += t => Label();
            edit.GuiInput += e =>
            {
                if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { Finish(null); edit.AcceptEvent(); }
            };
            col.AddChild(edit);
            var row = UiTheme.HBox(10);
            row.Alignment = BoxContainer.AlignmentMode.Center;
            keep = UiTheme.Button("close", "", () => Finish(null), min: new Vector2(170, 44));
            call = UiTheme.Button("check", "", () => Finish(edit.Text), UiTheme.ButtonLook.Main, min: new Vector2(170, 44));
            row.AddChild(keep);
            row.AddChild(call);
            col.AddChild(row);
            more = UiTheme.HBox(10);
            more.Alignment = BoxContainer.AlignmentMode.Center;
            stay = UiTheme.Button("paw", "", () => { var cb = onStay; Finish(null); cb?.Invoke(); }, min: new Vector2(170, 44));
            free = UiTheme.Button("exit", "", Free, UiTheme.ButtonLook.Danger, min: new Vector2(170, 44));
            more.AddChild(stay);
            more.AddChild(free);
            col.AddChild(more);
            var panel = UiTheme.Panel(col, UiTheme.Box(new Color(UiTheme.Cream, 0.97f), UiTheme.Brown, 3, 18, 20, 8));
            // (below the toasts, which say whose it is now)
            AddChild(UiTheme.CenterStrip(panel, top: true, 260));
            Visible = false;
        }

        public bool IsOpen => Visible && Dog != null;

        /// <summary>Asks for a name for this dog; done gets the name typed (null: keep the one it has).</summary>
        public void Open(Dog d, string heading, Action<string> onDone, Action stayOrCome = null, Action letGo = null)
        {
            Dog = d;
            done = onDone;
            onStay = stayOrCome; onFree = letGo;
            sure = false;
            more.Visible = stayOrCome != null || letGo != null;
            stay.Visible = stayOrCome != null;
            stay.Text = Short(d.Staying ? Loc.F("Come, {0}!", d.DogName) : Loc.F("Stay, {0}!", d.DogName));
            free.Visible = letGo != null;
            free.Text = Loc.T("Let go…");
            title.Text = heading;
            edit.Text = d.DogName;
            keep.Text = Short(Loc.F("Keep {0}", d.DogName));
            Label();
            Visible = true;
            edit.GrabFocus();
            edit.SelectAll();
            GameInput.Typing = true;
            GameInput.SetPointerLock(false);
        }

        void Label()
        {
            string t = DogsFeature.CleanName(edit.Text);
            call.Text = Short(t.Length == 0 || Dog == null || t == Dog.DogName ? Loc.T("Name it") : Loc.F("Call it {0}", t));
            call.Disabled = t.Length == 0;
        }

        /// <summary>"Let go...": the first press asks if one is sure, the second lets the dog go.</summary>
        void Free()
        {
            if (!sure) { sure = true; free.Text = Loc.T("Really let go?"); return; }
            var cb = onFree;
            Finish(null);
            cb?.Invoke();
        }

        static string Short(string s) => s.Length > 22 ? s[..21] + "…" : s;

        /// <summary>Closes it with this name (null: kept as it was).</summary>
        public void Finish(string name)
        {
            if (!IsOpen) return;
            var cb = done;
            Dog = null;
            done = null;
            onStay = null; onFree = null;
            Visible = false;
            edit.ReleaseFocus();
            GameInput.Typing = false;
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
            cb?.Invoke(name);
        }
    }
}
