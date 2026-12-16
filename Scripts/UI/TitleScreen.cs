// The title screen over a slowly turning view of the village: Continue (when there is a save), New Game, Join, the
// language, the graphics level, Quit.
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class TitleScreen : Control
    {
        VBoxContainer buttons;
        Label sub;

        void Relabel() => sub.Text = Loc.T("a cozy little village life");

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(14);
            col.SetAnchorsPreset(LayoutPreset.CenterLeft);
            col.Position = new Vector2(90, -170);
            AddChild(col);
            var title = UiTheme.Label(GameInfo.Title, 96, Color.FromHtml("#fff6e0"), outline: true);
            title.AddThemeConstantOverride("outline_size", 22);
            title.AddThemeColorOverride("font_outline_color", Color.FromHtml("#7a4a2b"));
            col.AddChild(title);
            sub = UiTheme.Label(Loc.T("a cozy little village life"), 26, Color.FromHtml("#fff6e0"), outline: true);
            col.AddChild(sub);
            col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 20) });
            buttons = UiTheme.VBox(10);
            col.AddChild(buttons);
            var ver = UiTheme.Label($"v{GameInfo.Version}", 14, Colors.White, outline: true);
            ver.SetAnchorsPreset(LayoutPreset.BottomRight);
            ver.GrowHorizontal = GrowDirection.Begin;
            ver.GrowVertical = GrowDirection.Begin;
            ver.Position = new Vector2(-80, -34);
            AddChild(ver);
        }

        public void Open()
        {
            UiTheme.Clear(buttons);
            var size = new Vector2(280, 54);
            if (SaveSystem.Exists) buttons.AddChild(UiTheme.Button(Loc.T("Continue"), () => Main.Instance.ContinueGame(), 24, size));
            buttons.AddChild(UiTheme.Button(Loc.T("New Game"), () => Main.Instance.OpenCreator(editing: false), 24, size));
            if (Net.NetFeature.Instance?.JoinScreen is { } join) buttons.AddChild(UiTheme.Button(Loc.T("Join a game"), join.Open, 24, size));
            buttons.AddChild(UiTheme.Button(Language.ButtonText, () => { Language.Cycle(); Relabel(); Open(); }, 24, size));
            buttons.AddChild(UiTheme.Button(World.GraphicsFeature.ButtonText, () => { World.GraphicsFeature.Cycle(); Open(); }, 24, size));
            buttons.AddChild(UiTheme.Button(Loc.T("Quit"), () => GetTree().Quit(), 24, size));
            Visible = true;
        }

        public void Close() => Visible = false;
    }
}
