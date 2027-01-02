// The offer to play streamed, for who would rather not wait for the world to be built: on the loading screen of a start, once a server on the
// network says it draws the game for others (Net/Shared/LanDiscovery.cs): in one's own world, which then runs here without a window, or in the
// server's, if it has one. The same is offered with every such server in "Join a game", and one's own world on the title screen.
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Net;
using Hearthwick.UI;

namespace Hearthwick.Stream
{
    public sealed partial class PlayOffer : CenterContainer
    {
        LanDiscovery lan;
        PanelContainer card;
        Label text;
        LanGame game;
        Button own, go;

        /// <summary>At this start it may be offered: one that was told nothing else to do.</summary>
        public static bool Wanted => Args.All.Keys.All(k => k is "lang" or "ui-scale" or "graphics" or "play-here" or "offer") && PlayStreamed.Possible;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            MouseFilter = MouseFilterEnum.Ignore;
            var row = UiTheme.HBox(16);
            row.AddChild(UiTheme.Icon("screen", 30));
            row.AddChild(text = UiTheme.Wrapped("", 400, 16, UiTheme.Ink));
            var ways = UiTheme.VBox(8);
            ways.AddChild(own = UiTheme.Button("home", Loc.T("In my own world"), () => PlayStreamed.Go(GetTree(), $"{game.Address}:{game.DrawPort}", game.Name, own: true), UiTheme.ButtonLook.Main, 18, new Vector2(230, 46)));
            ways.AddChild(go = UiTheme.Button("globe", Loc.T("In the server's world"), () => PlayStreamed.Go(GetTree(), $"{game.Address}:{game.PlayPort}", game.Name), UiTheme.ButtonLook.Plain, 17, new Vector2(230, 42)));
            row.AddChild(ways);
            card = UiTheme.Panel(row, UiTheme.Float(16, 14));
            card.Visible = false;
            AddChild(card);
            lan = new LanDiscovery();
            if (JoinPanel.LastJoined is { Length: > 0 } last) { var (h, p) = NetFeature.ParseAddress(last); lan.Also(h, p); }
        }

        /// <summary>A server that has room for one to play streamed there.</summary>
        public static bool Free(LanGame g) => (g.Streams || g.Draws) && g.Playing == "";

        /// <summary>There is something to click.</summary>
        public bool Shown => card?.Visible == true;

        public override void _Process(double delta)
        {
            lan?.Poll(System.Math.Min(delta, 0.5));
            game = lan?.Games.Where(Free).OrderByDescending(g => g.Draws).FirstOrDefault();
            card.Visible = game != null;
            if (game == null) return;
            (own.Visible, go.Visible) = (game.Draws, game.Streams);
            text.Text = Loc.F("Is this computer slow? {0} can draw the game for you: then this one has little to do.", game.Name);
        }

        public override void _ExitTree() { lan?.Dispose(); lan = null; }
    }
}
