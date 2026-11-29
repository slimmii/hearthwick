// Esc while playing: pauses the world. Resume, change your look, mark out a plot, camera options, save, controls, quit.
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class PauseMenu : Control
    {
        VBoxContainer col;
        Label controls;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.06f, 0.04f, 0.35f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            var outer = UiTheme.HBox(20);
            outer.SetAnchorsPreset(LayoutPreset.Center);
            outer.GrowHorizontal = GrowDirection.Both;
            outer.GrowVertical = GrowDirection.Both;
            AddChild(outer);
            col = UiTheme.VBox(10);
            col.CustomMinimumSize = new Vector2(320, 0);
            outer.AddChild(UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8)));
            controls = UiTheme.Label("", 16);
            outer.AddChild(UiTheme.Panel(controls, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8)));
        }

        public void Open()
        {
            UiTheme.Clear(col);
            var t = UiTheme.Label("Paused", 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(t);
            var size = new Vector2(300, 48);
            var w = GameWorld.Current;
            col.AddChild(UiTheme.Button("Resume", Close, 21, size));
            col.AddChild(UiTheme.Button("Change my look", () => { Close(); Main.Instance.OpenCreator(true); }, 21, size));
            if (w.Feature<Building.PlotsFeature>() is { } plots && w.Player.Riding == null)
                col.AddChild(UiTheme.Button("Mark out a new plot", () => { Close(); plots.Mode.Enter(); }, 21, size));
            col.AddChild(UiTheme.Button(w.Cam.MouseLook ? "Camera: mouse look" : "Camera: right-drag", () => { w.Cam.MouseLook = !w.Cam.MouseLook; Open(); }, 21, size));
            col.AddChild(UiTheme.Button("Save game", () => { SaveSystem.Save(w); w.Toast("Game saved"); }, 21, size));
            col.AddChild(UiTheme.Button("Quit to title", () => { Close(); SaveSystem.Save(w); Main.Instance.ShowTitle(); }, 21, size));
            col.AddChild(UiTheme.Button("Quit game", () => { SaveSystem.Save(w); GetTree().Quit(); }, 21, size));
            controls.Text =
                "Controls\n\n" +
                "WASD / arrows   move\n" +
                "Shift   sprint     Ctrl   walk\n" +
                "Space   jump\n" +
                "E   interact (build, ride, talk, board the train)\n" +
                "P   mark out a new plot\n" +
                "H   whistle for your horse\n" +
                "M   world map\n" +
                "T   on the train: skip to the next stop\n" +
                "G   wave\n" +
                "C   change your look\n" +
                "Right-drag / Q, Z   turn the camera\n" +
                "Mouse wheel   zoom\n" +
                "F1   show / hide help\n\n" +
                "Build mode\n" +
                "Left-click   use the tool\n" +
                "Right-drag   turn,  WASD   move\n" +
                "R   rotate,  PgUp / PgDn   floor\n" +
                "Ctrl+Z / Ctrl+Y   undo / redo\n" +
                "Esc   leave build mode\n\n" +
                "Plot mode\n" +
                "Drag on the ground   mark out a plot\n" +
                "R   turn its front,  Enter   claim it\n" +
                "Click your plot   build on it or remove it";
            Visible = true;
            GameInput.SetPointerLock(false);
            GetTree().Paused = true;
        }

        public void Close()
        {
            Visible = false;
            GetTree().Paused = false;
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
        }
    }
}
