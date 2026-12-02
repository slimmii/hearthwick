// The dedicated Hearthwick server: the game's own multiplayer server (Scripts/Net/Shared/GameServer.cs) without the
// game, for a world that stays up while nobody hosts it. Players join it with "Join a game" like any host.
//
//   tools/server.sh start [--world=dist/server/world.json] [--port=7777] [--bind=addr] [--name="My village"]
//   dotnet run -c Release --project Server -- --world=world.json [--seed=42]   (a new world 42 when the file is missing)
//
// --world is the server's own save file, in the game's save format: copy a save (user://save.json) to start from that
// world, or name a new file for a fresh world. It is written back every two minutes and on Ctrl+C, so never point it
// at the save file of a game you also play. What the server keeps itself: the lots, the plots, the clock and the
// players; the creatures and the train are run by one of the players' games (the one there longest), which sends the
// server a fresh copy of them every minute, so they are saved as they were.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Hearthwick.Net;

static class Program
{
    static int Main(string[] args)
    {
        string Arg(string name, string def = null) =>
            args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? (args.Contains($"--{name}") ? "" : def);

        string path = Arg("world");
        if (string.IsNullOrEmpty(path))
        {
            Console.Error.WriteLine("usage: hearthwick-server --world=<world.json> [--port=7777] [--bind=address] [--name=\"name\"] [--seed=N]");
            return 2;
        }
        JsonObject doc;
        if (File.Exists(path))
        {
            try { doc = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new InvalidDataException("not a JSON object"); }
            catch (Exception e) { Console.Error.WriteLine($"could not read {path}: {e.Message}"); return 1; }
            Console.WriteLine($"[server] world from {path}");
        }
        else
        {
            int seed = int.TryParse(Arg("seed", "1207"), out var s) ? s : 1207;
            doc = new JsonObject { ["version"] = 1, ["game"] = "Hearthwick", ["world_seed"] = seed };
            Console.WriteLine($"[server] {path} does not exist yet: a new world {seed} (the village starts as generated)");
        }

        var opt = new ServerOptions
        {
            Port = int.TryParse(Arg("port"), out var port) ? port : NetInfo.DefaultPort,
            Bind = Arg("bind"),
            Name = Arg("name", "Hearthwick"),
            GuestsPath = path + ".guests.json",
        };
        var server = new GameServer(opt, WorldDoc.ForServer(doc));

        void Save()
        {
            var d = server.Compose(null);
            d["version"] = 1;
            d["game"] = "Hearthwick";
            d["saved_at"] = DateTime.Now.ToString("s");
            try
            {
                var dir = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (var fs = File.Create(path + ".tmp"))
                using (var jw = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                    d.WriteTo(jw);
                File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) { Console.Error.WriteLine($"[server] could not save {path}: {e.Message}"); }
        }

        double sinceSave = 0;
        server.OnTick = dt =>
        {
            sinceSave += dt;
            if (sinceSave >= 120) { sinceSave = 0; Save(); }
        };
        using var stop = new CancellationTokenSource();
        // Ctrl+C and `kill` (tools/server.sh stop) both save first
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
        using var term = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGTERM, c => { c.Cancel = true; stop.Cancel(); });
        try { server.RunHere(stop.Token); }
        catch (InvalidOperationException e) { Console.Error.WriteLine($"[server] {e.Message}"); return 1; }
        Save();
        server.Stop("The server is shutting down");
        Console.WriteLine($"[server] saved {path}");
        return 0;
    }
}
