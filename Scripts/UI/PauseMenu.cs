// Esc while playing: pauses the world. Resume, change your look, mark out a plot, camera options, language, graphics, open the game to the
// network (multiplayer), save, controls, quit. With others in the game the world goes on (only your keys stop).
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class PauseMenu : Control, IPage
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
            var t = UiTheme.Label(Loc.T(online ? "Menu" : "Paused"), 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(t);
            var size = new Vector2(300, 48);
            var w = GameWorld.Current;
            col.AddChild(UiTheme.Button(Loc.T("Resume"), Close, 21, size));
            col.AddChild(UiTheme.Button(Loc.T("Change my look"), () => { Close(); Main.Instance.OpenCreator(true); }, 21, size));
            // the Pets page: every dog and horse of one's own, to call, tell to stay, rename or let go (Pets/PetsFeature.cs)
            if (w.Feature<Pets.PetsFeature>() is { } pets)
            {
                int n = pets.Collect().Count;
                col.AddChild(UiTheme.Button(n > 0 ? Loc.F("Pets ({0})", n) : Loc.T("Pets"), () => { Close(); pets.Toggle(true); }, 21, size));
            }
            if (w.Feature<Bags.BagFeature>() is { } bag)
                col.AddChild(UiTheme.Button(Loc.T("Bag"), () => { Close(); bag.Toggle(true); }, 21, size));
            if (w.Feature<Building.PlotsFeature>() is { } plots && w.Player.Riding == null)
                col.AddChild(UiTheme.Button(Loc.T("Mark out a new plot"), () => { Close(); plots.Mode.Enter(); }, 21, size));
            col.AddChild(UiTheme.Button(Loc.T(w.Cam.MouseLook ? "Camera: mouse look" : "Camera: right-drag"), () => { w.Cam.MouseLook = !w.Cam.MouseLook; Open(); }, 21, size));
            col.AddChild(UiTheme.Button(Language.ButtonText, () => { Language.Cycle(); Open(); }, 21, size));
            col.AddChild(UiTheme.Button(World.GraphicsFeature.ButtonText, () => { World.GraphicsFeature.Cycle(); Open(); }, 21, size));
            if (net != null) AddNet(net, size);
            if (net is not { Role: Net.NetRole.Guest })
                col.AddChild(UiTheme.Button(Loc.T("Save game"), () => { SaveSystem.Save(w); w.Toast(Loc.T("Game saved")); }, 21, size));
            col.AddChild(UiTheme.Button(Loc.T("Quit to title"), () => { Close(); SaveSystem.Save(w); Main.Instance.ShowTitle(); }, 21, size));
            col.AddChild(UiTheme.Button(Loc.T("Quit game"), () => { SaveSystem.Save(w); GetTree().Quit(); }, 21, size));
            controls.Text = ControlsText(online);
            Visible = true;
            GameInput.SetPointerLock(false);
            // with others in the world it goes on: only this player's keys stop
            GetTree().Paused = !online;
            GameInput.Typing = online;
        }

        // the controls, a line each ("@": only with others in the game; null: an empty line)
        static readonly string[] ControlLines =
        {
            Loc.N("Controls"),
            null,
            Loc.N("WASD / arrows   move"),
            Loc.N("Shift   sprint     Ctrl   walk"),
            Loc.N("Space   jump (again in the air: a front flip)"),
            Loc.N("E   interact (build, ride, talk, board the train, tame a dog)"),
            Loc.N("X   give a dog a treat     V   tell your dog to stay / come"),
            Loc.N("E   facing water: cast a line, pull when the float goes under"),
            Loc.N("J   journal"),
            Loc.N("I   your bag"),
            Loc.N("U   in the sea, with its crystal: become a mermaid, and back"),
            Loc.N("P   mark out a new plot"),
            Loc.N("H   whistle for your horse"),
            Loc.N("L   your pets: where they are; call, stay, rename"),
            Loc.N("M   world map"),
            Loc.N("T   on the train: skip to the next stop"),
            Loc.N("G   wave"),
            "@" + Loc.N("Enter   chat"),
            Loc.N("C   change your look"),
            Loc.N("Right-drag / Q, Z   turn the camera"),
            Loc.N("Mouse wheel   zoom"),
            Loc.N("F1   show / hide help"),
            null,
            Loc.N("Build mode"),
            Loc.N("Left-click   use the tool"),
            Loc.N("Right-drag   turn,  WASD   move"),
            Loc.N("R   rotate,  PgUp / PgDn   floor"),
            Loc.N("Ctrl+Z / Ctrl+Y   undo / redo"),
            Loc.N("Esc   leave build mode"),
            null,
            Loc.N("Plot mode"),
            Loc.N("Drag on the ground   mark out a plot"),
            Loc.N("R   turn its front,  Enter   claim it"),
            Loc.N("Click your plot   build on it or remove it"),
        };

        static string ControlsText(bool online) => string.Join("\n", ControlLines
            .Where(l => online || l == null || !l.StartsWith('@'))
            .Select(l => l == null ? "" : Loc.T(l.TrimStart('@'))));

        void AddNet(Net.NetFeature net, Vector2 size)
        {
            if (net.Role == Net.NetRole.None)
            {
                col.AddChild(UiTheme.Button(Loc.T("Open to network"), () =>
                {
                    var err = net.Host();
                    GameWorld.Current.Toast(err != null ? Net.NetText.Shown(err) : Loc.F("Others can join at {0}", net.JoinAddress));
                    Open();
                }, 21, size));
                return;
            }
            var names = string.Join(", ", System.Linq.Enumerable.Select(net.Others, o => o.PlayerName));
            var who = UiTheme.Label(names.Length > 0 ? Loc.F("Playing with {0}", names) : Loc.T("Nobody else is here yet"), 16, UiTheme.Ink);
            who.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            who.CustomMinimumSize = new Vector2(300, 0);
            who.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(who);
            if (net.Role == Net.NetRole.Host)
            {
                var at = UiTheme.Label(Loc.F("Others join at {0}", net.JoinAddress), 16, UiTheme.Ink);
                at.HorizontalAlignment = HorizontalAlignment.Center;
                col.AddChild(at);
                col.AddChild(UiTheme.Button(Loc.T("Close to network"), () => { Agents.AgentGatewayFeature.Instance?.Close(); net.Leave(); Open(); }, 21, size));
                AddAgents(size);
            }
            else col.AddChild(UiTheme.Button(Loc.F("Leave {0}", net.ServerName), () => { Close(); net.Leave(); }, 21, size));
        }

        /// <summary>AI agents (docs/agents.md): open the gateway, or say where they join and close it.</summary>
        void AddAgents(Vector2 size)
        {
            var ag = Agents.AgentGatewayFeature.Instance;
            if (ag == null) return;
            if (!ag.Open)
            {
                col.AddChild(UiTheme.Button(Loc.T("Let AI agents join"), () =>
                {
                    var err = ag.OpenGateway();
                    if (err == null) DisplayServer.ClipboardSet(ag.ClaudeCommand());
                    GameWorld.Current.Toast(err ?? Loc.F("AI agents join at {0} (the command to add it is on the clipboard)", ag.Url));
                    Open();
                }, 21, size));
                return;
            }
            var names = string.Join(", ", System.Linq.Enumerable.Select(ag.Players, p => p.Name));
            var at = UiTheme.Label(Loc.F("AI agents join at {0}", ag.Url) + (names.Length > 0 ? "\n" + Loc.F("Playing: {0}", names) : ""), 16, UiTheme.Ink);
            at.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(at);
            col.AddChild(UiTheme.Button(Loc.T("Send the AI agents home"), () => { ag.Close(); Open(); }, 21, size));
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
