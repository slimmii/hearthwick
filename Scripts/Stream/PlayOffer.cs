// The offer to play streamed, for who would rather not wait for the world to be built: on the loading screen of a start, once a server on the
// network says it draws the game for others (Net/Shared/LanDiscovery.cs). The same is offered with every such server in "Join a game".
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
        Button go;

        /// <summary>At this start it may be offered: one that was told nothing else to do.</summary>
        public static bool Wanted => Args.All.Keys.All(k => k is "lang" or "ui-scale" or "graphics" or "play-here" or "offer") && PlayStreamed.Possible;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            MouseFilter = MouseFilterEnum.Ignore;
            var row = UiTheme.HBox(16);
            row.AddChild(UiTheme.Icon("screen", 30));
            row.AddChild(text = UiTheme.Wrapped("", 400, 16, UiTheme.Ink));
            row.AddChild(go = UiTheme.Button("play", Loc.T("Play streamed"), () => PlayStreamed.Go(GetTree(), $"{game.Address}:{game.PlayPort}", game.Name), UiTheme.ButtonLook.Main, 18, new Vector2(190, 48)));
            card = UiTheme.Panel(row, UiTheme.Float(16, 14));
            card.Visible = false;
            AddChild(card);
            lan = new LanDiscovery();
            if (JoinPanel.LastJoined is { Length: > 0 } last) { var (h, p) = NetFeature.ParseAddress(last); lan.Also(h, p); }
        }

        /// <summary>There is something to click.</summary>
        public bool Shown => card?.Visible == true;

        public override void _Process(double delta)
        {
            lan?.Poll(System.Math.Min(delta, 0.5));
            game = lan?.Games.FirstOrDefault(g => g.Streams && g.Playing == "");
            card.Visible = game != null;
            if (game != null) text.Text = Loc.F("Is this computer slow? {0} can draw the game for you: then this one has little to do.", game.Name);
        }

        public override void _ExitTree() { lan?.Dispose(); lan = null; }
    }
}
