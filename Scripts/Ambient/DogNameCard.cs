// The little card that asks what a dog one just tamed is to be called (DogsFeature.OfferName; the pause menu offers it
// again for one's own dogs). The name it came with is filled in: Enter or "Call it ..." gives it the typed name,
// Esc or "Keep ..." leaves it as it is. While it is open the keys type (GameInput.Typing) and the pointer is free.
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
        Button keep, call;
        Action<string> done;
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
            edit = new LineEdit { MaxLength = DogsFeature.MaxName, SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "A name" };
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
            keep = UiTheme.Button("", () => Finish(null), 18, new Vector2(170, 44));
            call = UiTheme.Button("", () => Finish(edit.Text), 18, new Vector2(170, 44));
            row.AddChild(keep);
            row.AddChild(call);
            col.AddChild(row);
            var panel = UiTheme.Panel(col, UiTheme.Box(new Color(UiTheme.Cream, 0.97f), UiTheme.Brown, 3, 18, 20, 8));
            // (below the toasts, which say whose it is now)
            AddChild(UiTheme.CenterStrip(panel, top: true, 260));
            Visible = false;
        }

        public bool IsOpen => Visible && Dog != null;

        /// <summary>Asks for a name for this dog; done gets the name typed (null: keep the one it has).</summary>
        public void Open(Dog d, string heading, Action<string> onDone)
        {
            Dog = d;
            done = onDone;
            title.Text = heading;
            edit.Text = d.DogName;
            keep.Text = Short($"Keep {d.DogName}");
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
            call.Text = Short(t.Length == 0 || Dog == null || t == Dog.DogName ? "Name it" : $"Call it {t}");
            call.Disabled = t.Length == 0;
        }

        static string Short(string s) => s.Length > 22 ? s[..21] + "…" : s;

        /// <summary>Closes it with this name (null: kept as it was).</summary>
        public void Finish(string name)
        {
            if (!IsOpen) return;
            var cb = done;
            Dog = null;
            done = null;
            Visible = false;
            edit.ReleaseFocus();
            GameInput.Typing = false;
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
            cb?.Invoke(name);
        }
    }
}
