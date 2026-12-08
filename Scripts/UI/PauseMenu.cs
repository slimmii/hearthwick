// Esc while playing: pauses the world. Resume, change your look, mark out a plot, camera options, open the game to the
// network (multiplayer), save, controls, quit. With others in the game the world goes on (only your keys stop).
using System.Linq;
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
            var net = Net.NetFeature.Instance;
            // (hosting counts at once, before the server has welcomed us)
            bool online = net is { Role: not Net.NetRole.None };
            var t = UiTheme.Label(online ? "Menu" : "Paused", 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(t);
            var size = new Vector2(300, 48);
            var w = GameWorld.Current;
            col.AddChild(UiTheme.Button("Resume", Close, 21, size));
            col.AddChild(UiTheme.Button("Change my look", () => { Close(); Main.Instance.OpenCreator(true); }, 21, size));
            // one's own dogs (those told to stay first, wherever they are, so they can be called; then the nearest): a card to
            // rename one, tell it to stay or come, or let it go
            if (w.Feature<Ambient.DogsFeature>() is { } dogs)
                foreach (var d in dogs.MyDogs.OrderBy(d => d.Staying ? 0 : 1).ThenBy(d => d.GlobalPosition.DistanceSquaredTo(w.Player.GlobalPosition)).Take(4).ToList())
                {
                    var dog = d;
                    var b = UiTheme.Button(dog.Staying ? $"{dog.DogName} (staying)…" : $"{dog.DogName}…", () => { Close(); dogs.OfferName(dog, false); }, 21, size);
                    b.ClipText = true;
                    col.AddChild(b);
                }
            if (w.Feature<Building.PlotsFeature>() is { } plots && w.Player.Riding == null)
                col.AddChild(UiTheme.Button("Mark out a new plot", () => { Close(); plots.Mode.Enter(); }, 21, size));
            col.AddChild(UiTheme.Button(w.Cam.MouseLook ? "Camera: mouse look" : "Camera: right-drag", () => { w.Cam.MouseLook = !w.Cam.MouseLook; Open(); }, 21, size));
            if (net != null) AddNet(net, size);
            if (net is not { Role: Net.NetRole.Guest })
                col.AddChild(UiTheme.Button("Save game", () => { SaveSystem.Save(w); w.Toast("Game saved"); }, 21, size));
            col.AddChild(UiTheme.Button("Quit to title", () => { Close(); SaveSystem.Save(w); Main.Instance.ShowTitle(); }, 21, size));
            col.AddChild(UiTheme.Button("Quit game", () => { SaveSystem.Save(w); GetTree().Quit(); }, 21, size));
            controls.Text =
                "Controls\n\n" +
                "WASD / arrows   move\n" +
                "Shift   sprint     Ctrl   walk\n" +
                "Space   jump (again in the air: a front flip)\n" +
                "E   interact (build, ride, talk, board the train, tame a dog)\n" +
                "X   give a dog a treat     V   tell your dog to stay / come\n" +
                "E   facing water: cast a line, pull when the float goes under\n" +
                "J   journal\n" +
                "P   mark out a new plot\n" +
                "H   whistle for your horse\n" +
                "M   world map\n" +
                "T   on the train: skip to the next stop\n" +
                "G   wave\n" +
                (online ? "Enter   chat\n" : "") +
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
            // with others in the world it goes on: only this player's keys stop
            GetTree().Paused = !online;
            GameInput.Typing = online;
        }

        void AddNet(Net.NetFeature net, Vector2 size)
        {
            if (net.Role == Net.NetRole.None)
            {
                col.AddChild(UiTheme.Button("Open to network", () =>
                {
                    var err = net.Host();
                    GameWorld.Current.Toast(err ?? $"Others can join at {net.JoinAddress}");
                    Open();
                }, 21, size));
                return;
            }
            var names = string.Join(", ", System.Linq.Enumerable.Select(net.Others, o => o.PlayerName));
            var who = UiTheme.Label(names.Length > 0 ? $"Playing with {names}" : "Nobody else is here yet", 16, UiTheme.Ink);
            who.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            who.CustomMinimumSize = new Vector2(300, 0);
            who.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(who);
            if (net.Role == Net.NetRole.Host)
            {
                var at = UiTheme.Label($"Others join at {net.JoinAddress}", 16, UiTheme.Ink);
                at.HorizontalAlignment = HorizontalAlignment.Center;
                col.AddChild(at);
                col.AddChild(UiTheme.Button("Close to network", () => { Agents.AgentGatewayFeature.Instance?.Close(); net.Leave(); Open(); }, 21, size));
                AddAgents(size);
            }
            else col.AddChild(UiTheme.Button($"Leave {net.ServerName}", () => { Close(); net.Leave(); }, 21, size));
        }

        /// <summary>AI agents (docs/agents.md): open the gateway, or say where they join and close it.</summary>
        void AddAgents(Vector2 size)
        {
            var ag = Agents.AgentGatewayFeature.Instance;
            if (ag == null) return;
            if (!ag.Open)
            {
                col.AddChild(UiTheme.Button("Let AI agents join", () =>
                {
                    var err = ag.OpenGateway();
                    if (err == null) DisplayServer.ClipboardSet(ag.ClaudeCommand());
                    GameWorld.Current.Toast(err ?? $"AI agents join at {ag.Url} (the command to add it is on the clipboard)");
                    Open();
                }, 21, size));
                return;
            }
            var names = string.Join(", ", System.Linq.Enumerable.Select(ag.Players, p => p.Name));
            var at = UiTheme.Label($"AI agents join at {ag.Url}" + (names.Length > 0 ? $"\nPlaying: {names}" : ""), 16, UiTheme.Ink);
            at.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(at);
            col.AddChild(UiTheme.Button("Send the AI agents home", () => { ag.Close(); Open(); }, 21, size));
        }

        public void Close()
        {
            if (Visible) GameInput.Typing = false;
            Visible = false;
            GetTree().Paused = false;
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
        }
    }
}
