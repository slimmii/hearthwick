// The frames per second, small at the top of the screen, also on the title screen and with the HUD hidden. Off unless
// turned on on the graphics screen; kept in user://settings.cfg (as the minimap is).
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    [GameFeature("fps", 332)]
    public sealed partial class FpsFeature : Node, IGameFeature
    {
        const string File = "user://settings.cfg";
        static bool? on;
        Label label;
        double next;

        public static bool On => on ??= Load();

        static bool Load()
        {
            var cfg = new ConfigFile();
            return cfg.Load(File) == Error.Ok && (bool)cfg.GetValue("hud", "fps", false);
        }

        public static void Turn(bool to)
        {
            on = to;
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("hud", "fps", to);
            cfg.Save(File);
        }

        public void Init(GameWorld w)
        {
            ProcessMode = ProcessModeEnum.Always;   // (it counts on while the game is paused)
            if (DisplayServer.GetName() == "headless") SetProcess(false);
        }

        public override void _Process(double delta)
        {
            if (label == null)
            {
                if (!On || UiRoot.Instance == null) return;
                label = UiTheme.Label("", 16, Colors.White, outline: true);
                label.Name = "Fps";
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.MouseFilter = Control.MouseFilterEnum.Ignore;
                label.ZIndex = 50;   // (over the menus)
                label.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
                label.GrowHorizontal = Control.GrowDirection.Both;
                label.OffsetTop = 6;
                UiRoot.Instance.Root.AddChild(label);
            }
            label.Visible = On;
            next -= delta;
            if (!On || next > 0) return;
            next = 0.25;
            label.Text = Loc.F("{0} fps", Engine.GetFramesPerSecond());
        }

        public override void _ExitTree()
        {
            if (label != null && IsInstanceValid(label)) label.QueueFree();
        }
    }
}
