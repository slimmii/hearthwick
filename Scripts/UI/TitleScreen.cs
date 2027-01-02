// The title screen over a slowly turning view of the village: Continue (when there is a save: the green one), New Game, Join,
// the settings (GameSettings, in a panel beside the buttons, the graphics screen behind it), Quit; the languages by their own
// names at the bottom, for who cannot read the rest yet.
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class TitleScreen : Control
    {
        VBoxContainer buttons, settings;
        PanelContainer panel;
        HBoxContainer languages;
        Label sub;
        /// <summary>A server on the network that would draw one's own world (Stream/OwnWorld.cs): looked for while the title is there.</summary>
        Net.LanDiscovery lan;
        Net.LanGame draws;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(12);
            col.SetAnchorsPreset(LayoutPreset.CenterLeft);
            col.GrowVertical = GrowDirection.Both;
            col.OffsetLeft = 90;
            AddChild(col);
            var title = UiTheme.Label(GameInfo.Title, 96, Color.FromHtml("#fff6e0"), outline: true);
            title.AddThemeConstantOverride("outline_size", 22);
            title.AddThemeColorOverride("font_outline_color", Color.FromHtml("#7a4a2b"));
            col.AddChild(title);
            sub = UiTheme.Label("", 26, Color.FromHtml("#fff6e0"), outline: true);
            col.AddChild(sub);
            col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
            var row = UiTheme.HBox(18);
            col.AddChild(row);
            buttons = UiTheme.VBox(10);
            row.AddChild(buttons);
            settings = UiTheme.VBox(12);
            settings.CustomMinimumSize = new Vector2(560, 0);
            panel = UiTheme.Panel(settings, UiTheme.Float(20, 18));
            panel.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            panel.Visible = false;
            row.AddChild(panel);

            languages = UiTheme.HBox(5);
            languages.SetAnchorsPreset(LayoutPreset.BottomLeft);
            languages.GrowVertical = GrowDirection.Begin;
            languages.OffsetLeft = 90; languages.OffsetBottom = -24;
            AddChild(languages);
            var ver = UiTheme.Label($"v{GameInfo.Version}", 14, Colors.White, outline: true);
            ver.SetAnchorsPreset(LayoutPreset.BottomRight);
            ver.GrowHorizontal = GrowDirection.Begin;
            ver.GrowVertical = GrowDirection.Begin;
            ver.OffsetRight = -24; ver.OffsetBottom = -18;
            AddChild(ver);
        }

        public void Open()
        {
            sub.Text = Loc.T("a cozy little village life");
            UiTheme.Clear(buttons); UiTheme.Clear(languages); UiTheme.Clear(settings);
            void Add(string icon, string text, System.Action press, UiTheme.ButtonLook look = UiTheme.ButtonLook.Plain)
            {
                var b = UiTheme.Button(icon, text, press, look, 22, new Vector2(290, 54));
                b.Alignment = HorizontalAlignment.Left;
                buttons.AddChild(b);
            }
            bool saved = SaveSystem.Exists;
            if (saved) Add("play", Loc.T("Continue"), () => _ = Main.Instance.ContinueGame(), UiTheme.ButtonLook.Main);
            Add("sparkles", Loc.T("New Game"), () => Main.Instance.OpenCreator(editing: false), saved ? UiTheme.ButtonLook.Plain : UiTheme.ButtonLook.Main);
            if (draws is { } at) Add("screen", Loc.T("My world, streamed"), () => Stream.PlayStreamed.Go(GetTree(), $"{at.Address}:{at.DrawPort}", at.Name, own: true));
            if (Net.NetFeature.Instance?.JoinScreen is { } join) Add("people", Loc.T("Join a game"), join.Open);
            Add("tools", Loc.T("Settings"), () => { panel.Visible = !panel.Visible; Open(); }, panel.Visible ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain);
            Add("exit", Loc.T("Quit"), () => GetTree().Quit());
            if (panel.Visible)
            {
                settings.AddChild(UiTheme.Title(Loc.T("Settings"), 24));
                GameSettings.Fill(settings, inGame: false, Open, () => { Close(); GraphicsScreen.Show(Open); });
            }
            foreach (var (code, name) in Loc.Languages)
            {
                var b = UiTheme.Button(name, () => { Language.Choose(code); Open(); }, 15, new Vector2(0, 34));
                UiTheme.Look(b, code == Loc.Lang ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Plain, 9, 11);
                languages.AddChild(b);
            }
            Visible = true;
        }

        public void Close()
        {
            Visible = false;
            lan?.Dispose(); lan = null;
        }

        public override void _ExitTree() { lan?.Dispose(); lan = null; }

        public override void _Process(double delta)
        {
            if (!Visible || !Stream.PlayOffer.Wanted) return;
            if (lan == null)
            {
                lan = new Net.LanDiscovery();
                if (Net.JoinPanel.LastJoined is { Length: > 0 } last) { var (h, p) = Net.NetFeature.ParseAddress(last); lan.Also(h, p); }
            }
            lan.Poll(System.Math.Min(delta, 0.5));
            var now = lan.Games.FirstOrDefault(g => g.Draws && Stream.PlayOffer.Free(g));
            if (now?.Address == draws?.Address && now?.DrawPort == draws?.DrawPort) return;
            draws = now;
            Open();
        }
    }
}
