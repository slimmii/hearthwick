// A server without a world: it only draws (--draw-server[=port], with Godot's --headless; tools/server.sh start --draw). Who plays on a slow
// computer has their own world running there, without a window, and this machine draws it for them (docs/streaming.md, One's own world). It builds
// nothing and holds nothing in memory but the gateway till somebody comes; then a game starts as it does on a dedicated host
// (BodyStarter.cs). It answers the games that look on the network (Net/Shared/LanDiscovery.cs), on UDP, by the same number as its TCP port.
//   --draw-server[=7777] [--name="The machine upstairs"] [--bind=addr] [--play-flags="..."]
using System;
using System.Runtime.InteropServices;
using Godot;
using Hearthwick.Core;
using Hearthwick.Net;

namespace Hearthwick.Stream
{
    public sealed partial class DrawServer : Node
    {
        public static bool Wanted => Args.Has("draw-server");

        PlayGateway gateway;
        LanAnswer answer;
        PosixSignalRegistration term, intr;
        volatile bool stop;

        public override void _Ready()
        {
            string err = Open();
            if (err != null) { GD.PrintErr($"[draw] could not open: {err}"); GetTree().Quit(1); return; }
            // (nothing here moves: a few looks a second at what the network asks)
            Engine.MaxFps = 20;
            void Stop(PosixSignalContext c) { c.Cancel = true; stop = true; }
            try { term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop); intr = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop); }
            catch (Exception e) { GD.PrintErr($"[draw] no signal handlers: {e.Message}"); }
        }

        string Open()
        {
            if (OS.GetName() != "Linux") return "drawing for others needs a server on Linux";
            int port = int.TryParse(Args.Get("draw-server"), out int p) ? p : int.TryParse(Args.Get("port"), out p) ? p : NetInfo.DefaultPort;
            string name = Args.Get("name") is { Length: > 0 } n ? n : System.Environment.MachineName, bind = Args.Get("bind");
            var start = new BodyStarter(ProjectSettings.GlobalizePath("user://play_streamed"));
            gateway = new PlayGateway(new PlayGatewayOptions
            {
                Port = port, Bind = bind, Dir = start.Dir, StartBody = start.Start, Log = m => GD.Print(m), HasWorld = false, WorldProtocol = NetInfo.ProtocolVersion,
            });
            if (gateway.Start() is string no) { gateway = null; return no; }
            try { answer = new LanAnswer(gateway.Port, bind, () => LanGame.Drawing(name, gateway.Port, gateway.Playing)); }
            catch (Exception e) { GD.PrintErr($"[draw] nobody finds this by looking on the network: {e.Message}"); }
            GD.Print($"[draw] \"{name}\" is open: it has no world of its own and draws those of others, TCP {gateway.Port}, {(BodyStarter.Xvfb() is string x ? "on a screen of its own (" + x + ")" : "in a window on this screen (no Xvfb: tools/get_xvfb.sh)")}");
            return null;
        }

        public override void _Process(double delta)
        {
            answer?.Poll();
            if (!stop) return;
            stop = false;
            GD.Print("[draw] closing");
            GetTree().Quit();
        }

        public override void _ExitTree()
        {
            term?.Dispose(); intr?.Dispose();
            answer?.Dispose(); answer = null;
            gateway?.Dispose(); gateway = null;   // (whoever plays gets a moment: their files go home)
        }
    }
}
