// The dedicated Hearthwick server: the game's own multiplayer server (Scripts/Net/Shared/GameServer.cs) without the
// game, for a world that stays up while nobody hosts it. Players join it with "Join a game" like any host.
//
//   tools/server.sh start [--world=dist/server/world.json] [--port=7777] [--bind=addr] [--name="My village"]
//   dotnet run -c Release --project Server -- --world=world.json [--seed=42]   (a new world 42 when the file is missing)
//   ... --agents[=8780] [--game="godot-mono --path ."] [--agents-bind=addr --agents-token=t] [--agents-max=4]
//       AI agents join over MCP (docs/agents.md): each gets a headless copy of the game (--game, or $HW_GAME; by default
//       godot-mono on the project this server was built from) that joins this server as a player.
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
using Hearthwick.Agents;
using Hearthwick.Net;

static class Program
{
    /// <summary>godot-mono on the project this server sits in (the folder with project.godot above it).</summary>
    static string DefaultGame()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "project.godot"))) return $"godot-mono --path \"{d.FullName}\"";
        return "godot-mono";
    }

    /// <summary>A command line split into words ("double quotes" keep spaces).</summary>
    static System.Collections.Generic.List<string> SplitArgs(string s)
    {
        var l = new System.Collections.Generic.List<string>();
        var cur = new System.Text.StringBuilder();
        bool q = false, any = false;
        foreach (char ch in s)
        {
            if (ch == '"') { q = !q; any = true; continue; }
            if (char.IsWhiteSpace(ch) && !q) { if (any || cur.Length > 0) l.Add(cur.ToString()); cur.Clear(); any = false; continue; }
            cur.Append(ch);
        }
        if (any || cur.Length > 0) l.Add(cur.ToString());
        return l;
    }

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
            Dedicated = true,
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

        AgentGateway agents = null;
        if (Arg("agents") != null)
        {
            var game = Arg("game") ?? Environment.GetEnvironmentVariable("HW_GAME") ?? DefaultGame();
            var parts = SplitArgs(game);
            if (parts.Count == 0) { Console.Error.WriteLine("[server] --agents needs --game=\"<program> [args]\""); return 2; }
            if (!parts.Contains("--headless")) parts.Add("--headless");
            agents = new AgentGateway(new GatewayOptions
            {
                Port = int.TryParse(Arg("agents"), out var ap) ? ap : 8780,
                Bind = Arg("agents-bind"), Token = Arg("agents-token"),
                JoinAddress = $"127.0.0.1:{opt.Port}",
                WorldSeed = (int?)doc["world_seed"] ?? 1207,
                GameExe = parts[0], GameArgs = parts.Skip(1).ToList(),
                GameFlags = args.Contains("--agents-cheats") ? new() { "--agent-cheats" } : new(),
                MaxAgents = int.TryParse(Arg("agents-max"), out var am) ? am : 4,
                Spares = int.TryParse(Arg("agents-spares"), out var sp) ? sp : 1,
                Dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".", "agents"),
                Log = Console.WriteLine,
            });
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
        if (agents != null)
        {
            // (once the server listens: the agents' games join it)
            var t = new Thread(() =>
            {
                Thread.Sleep(500);
                var err = agents.Start();
                if (err != null) Console.Error.WriteLine($"[server] agents: {err}");
            }) { IsBackground = true };
            t.Start();
        }
        try { server.RunHere(stop.Token); }
        catch (InvalidOperationException e) { Console.Error.WriteLine($"[server] {e.Message}"); return 1; }
        agents?.Stop();
        Save();
        server.Stop("The server is shutting down");
        Console.WriteLine($"[server] saved {path}");
        return 0;
    }
}
