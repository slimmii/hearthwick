// Engine-free checks of the agent gateway (Scripts/Agents/Shared/AgentGateway.cs, docs/agents.md). The gateway starts
// its agents' bodies as games; here the "game" is this program again with --agent: a fake that serves the few tools the
// gateway uses (agent_info, agent_join, agent_leave) and two to play with (look, say), like the real game's agent mode.
// `dotnet run -c Release` in this folder; tools/ci.sh runs it. Exit code 1 on any failure.
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Hearthwick.Agents;
using Hearthwick.Mcp;

static class Program
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + what); }
    }

    static string Arg(string[] args, string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    static int Main(string[] args)
    {
        if (args.Contains("--agent")) return FakeGame(args);
        if (CrewTest.IsClaude(args)) return CrewTest.FakeClaude(args);
        try { if (!args.Contains("--crew")) { Run().GetAwaiter().GetResult(); Together().GetAwaiter().GetResult(); } CrewTest.Run(Check).GetAwaiter().GetResult(); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + e); }
        Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed");
        return failed == 0 ? 0 : 1;
    }

    // ---- the fake game: an agent's body

    static int FakeGame(string[] args)
    {
        int parent = int.Parse(Arg(args, "agent-parent") ?? "0");
        if (Serve(int.Parse(Arg(args, "mcp")), Arg(args, "mcp-token"), 1) is { } err) { Console.Error.WriteLine(err); return 1; }
        Console.WriteLine("[fake] MCP server listening");
        while (true)
        {
            Thread.Sleep(200);
            if (parent > 0) { try { if (System.Diagnostics.Process.GetProcessById(parent).HasExited) return 0; } catch { return 0; } }
        }
    }

    /// <summary>One game of a program (nth: the first opens others beside it, agent_another, but no more than three in all).</summary>
    static string Serve(int port, string token, int nth)
    {
        string name = null;
        int wakes = 0;
        JsonNode peers = new JsonArray();
        var core = new McpServerCore { Token = token };
        int games = 1;
        void Tool(string n) => core.Tools.Add(new McpToolInfo { Name = n, Description = n, InputSchema = McpSchema.Object() });
        foreach (var n in new[] { "agent_info", "agent_join", "agent_leave", "agent_another", "agent_peers", "agent_wake", "look", "say" }) Tool(n);
        core.Invoke = (tool, a) =>
        {
            var r = tool switch
            {
                "agent_info" => McpToolResult.Json(new JsonObject { ["ready"] = true, ["online"] = name != null, ["name"] = name, ["chat_waiting"] = CrewTest.ChatWaits ? 1 : 0 }),
                "agent_peers" => McpToolResult.Json(new JsonObject { ["peers"] = (peers = a["names"]?.DeepClone() ?? new JsonArray()).DeepClone() }),
                "agent_join" when a["name"]?.GetValue<string>() == "Refused" => McpToolResult.Error("the server said no"),
                "agent_join" => McpToolResult.Json(new JsonObject { ["joined"] = "Test", ["name"] = name = a["name"]?.GetValue<string>(), ["address"] = a["address"]?.DeepClone(), ["home"] = a["home"]?.DeepClone(), ["arrive"] = a["arrive"]?.DeepClone() }),
                // (Hazel has written nothing down)
                "agent_wake" => McpToolResult.Json(new JsonObject { ["notes"] = name == "Hazel" ? new JsonArray() : new JsonArray($"[1] plan (today, 08:00): {name}, wake {++wakes}") }),
                // (Mute never answers again)
                "agent_leave" when name == "Mute" => null,
                "agent_leave" => McpToolResult.Json(new JsonObject { ["left"] = name }),
                "agent_another" when nth > 1 || games == 3 => McpToolResult.Error("no room"),
                "agent_another" => Serve(a["port"].GetValue<int>(), a["token"]?.GetValue<string>(), ++games) is { } no ? McpToolResult.Error(no) : McpToolResult.Json(new JsonObject { ["starting"] = true }),
                "say" => McpToolResult.Json(new JsonObject { ["said"] = a?["text"]?.DeepClone() }),
                "look" => McpToolResult.Json(new JsonObject { ["me"] = name, ["pid"] = Environment.ProcessId, ["game"] = nth, ["peers"] = peers.DeepClone() }),
                _ => McpToolResult.Error("no " + tool),
            };
            if (r == null) return new TaskCompletionSource<McpToolResult>().Task;
            if (tool == "agent_leave") name = null;
            return Task.FromResult(r);
        };
        // (a moment, as a world being generated takes)
        Thread.Sleep(300);
        var runner = new McpServerRunner();
        return runner.Start(core, port);
    }

    // ---- the checks

    public static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    static string Text(McpToolResult r) => string.Join("\n", r.Content.Select(c => c["text"]?.GetValue<string>()));

    static async Task Run()
    {
        // the protocol: a server open to the network needs its token
        var open = new McpServerCore { AnyHost = true };
        var req = new McpHttpRequest { Method = "POST", Body = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"ping\"}" };
        req.Headers["host"] = "192.168.1.5:8790";
        Check((await open.HandleAsync(req)).Status == 403, "AnyHost without a token still refuses another Host");
        open.Token = "secret";
        req.Headers["authorization"] = "Bearer secret";
        Check((await open.HandleAsync(req)).Status == 200, "AnyHost with its token takes a request from the network");
        req.Headers["authorization"] = "Bearer wrong";
        Check((await open.HandleAsync(req)).Status == 401, "a wrong token is refused");
        var noToken = new AgentGateway(new GatewayOptions { Bind = "*", GameExe = "x", Dir = Path.GetTempPath() });
        Check(noToken.Start() != null, "the gateway refuses the network without a token");

        string dir = Path.Combine(Path.GetTempPath(), "hw-agenttest-" + Environment.ProcessId);
        // (what a build before this one kept: its tools must not be what a session is told now)
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "tools.json"), "[{\"name\":\"long_gone\",\"description\":\"\",\"inputSchema\":{\"type\":\"object\"}}]");
        int port = FreePort();
        var log = new System.Collections.Concurrent.ConcurrentQueue<string>();
        int arrivals = 0;
        var gw = new AgentGateway(new GatewayOptions
        {
            Port = port, JoinAddress = "127.0.0.1:7999", WorldSeed = 42,
            GameExe = Environment.ProcessPath, MaxAgents = 2, Spares = 1, PerProgram = 1, Dir = dir, Log = log.Enqueue,
            // (the first is told where to come in, the second's answer fails: they come in all the same)
            Arrive = () => ++arrivals == 1 ? Task.FromResult(new JsonObject { ["position"] = new JsonArray(1, 2, 3), ["beside"] = "Maple" }) : Task.FromException<JsonObject>(new Exception("nowhere")),
        });
        var err = gw.Start();
        Check(err == null, "the gateway starts: " + err);
        if (err != null) return;
        string url = $"http://127.0.0.1:{port}/mcp";
        try
        {
            var a = new McpClient(url, null);
            await a.Initialize();
            var tools = await a.ListTools();
            Check(tools.Any(t => t.Name == "join") && tools.Any(t => t.Name == "look"), $"tools/list has join and the agents' own tools ({string.Join(", ", tools.Select(t => t.Name))})");
            Check(!tools.Any(t => t.Name == "long_gone"), "tools kept by another build are not handed out");
            Check(!tools.Any(t => t.Name.StartsWith("agent_")), "the gateway's own use of agent_join / agent_leave is hidden");
            Check(File.Exists(Path.Combine(dir, "tools.json")), "the agents' tools are kept for the next start");

            var before = await a.Call("look", new JsonObject());
            Check(before.IsError && Text(before).Contains("join"), "a tool before join says to join first");
            var bad = await a.Call("join", new JsonObject());
            Check(bad.IsError, "join without a name is refused");
            var j = await a.Call("join", new JsonObject { ["name"] = "Rowan" });
            Check(!j.IsError && j.Structured?["name"]?.GetValue<string>() == "Rowan", "join gives the agent a player: " + Text(j));
            Check(j.Structured?["address"]?.GetValue<string>() == "127.0.0.1:7999", "the body joins the gateway's game");
            Check((string)j.Structured?["arrive"]?["beside"] == "Maple" && (int?)j.Structured?["arrive"]?["position"]?[2] == 3, "the body is told where to come into the world: " + Text(j));
            Check(j.Structured?["home"]?.GetValue<string>()?.StartsWith(dir) == true, "who the player is is kept in the gateway's folder");
            Check(j.Structured?["notebook"]?["notes"]?[0]?.GetValue<string>()?.EndsWith("Rowan, wake 1") == true && Text(j).Contains("Your notebook"), "the notebook's first page comes with the join: " + j.Structured?.ToJsonString());
            var look = await a.Call("look", new JsonObject());
            Check(!look.IsError && look.Structured?["me"]?.GetValue<string>() == "Rowan", "a tool goes to the agent's own game");
            int pidA = look.Structured?["pid"]?.GetValue<int>() ?? 0;
            var again = await a.Call("join", new JsonObject { ["name"] = "Rowan" });
            Check(again.IsError && Text(again).Contains("already"), "joining twice in one session is refused");

            // a second agent gets a body of its own (the spare started after the first join)
            var b = new McpClient(url, null);
            await b.Initialize();
            var jb = await b.Call("join", new JsonObject { ["name"] = "Wren" });
            Check(!jb.IsError && jb.Structured?["arrive"] == null, "a second agent joins, with nobody to say where: " + Text(jb));
            var lb = await b.Call("look", new JsonObject());
            Check(lb.Structured?["me"]?.GetValue<string>() == "Wren" && lb.Structured?["pid"]?.GetValue<int>() != pidA, "the second agent has its own game");
            JsonNode peersA = null;
            for (int i = 0; i < 20; i++)
            {
                peersA = (await a.Call("look", new JsonObject())).Structured?["peers"];
                if (peersA is JsonArray pa && pa.Count == 1) break;
                await Task.Delay(100);
            }
            Check(peersA is JsonArray pa1 && pa1.Count == 1 && pa1[0]?.GetValue<string>() == "Wren", $"each body is told the other agents' names ({peersA?.ToJsonString()})");
            var c = new McpClient(url, null);
            await c.Initialize();
            var full = await c.Call("join", new JsonObject { ["name"] = "Hazel" });
            Check(full.IsError && Text(full).Contains("full"), "no more agents than MaxAgents: " + Text(full));
            Check(gw.Players.Count == 2, $"the gateway knows its two players ({gw.Players.Count})");

            // the first agent comes back in a new session (its client restarted): it takes its body over
            var a2 = new McpClient(url, null);
            await a2.Initialize();
            var back = await a2.Call("join", new JsonObject { ["name"] = "rowan" });
            Check(!back.IsError && Text(back).Contains("back"), "the same name in a new session takes its player over: " + Text(back));
            Check(back.Structured?["notebook"]?["notes"]?[0]?.GetValue<string>()?.EndsWith("Rowan, wake 2") == true, "and with taking the body over: " + back.Structured?.ToJsonString());
            var l2 = await a2.Call("look", new JsonObject());
            Check(l2.Structured?["pid"]?.GetValue<int>() == pidA, "it is the same body");
            bool oldGone = false;
            try { await a.Call("look", new JsonObject()); } catch (McpToolException e) { oldGone = e.Message.Contains("404"); }
            Check(oldGone, "the old session is over");

            // leaving: the body goes; the session's tools say to join again
            var lv = await a2.Call("leave", new JsonObject());
            Check(!lv.IsError, "leave");
            await Task.Delay(500);
            Check(AliveProcess(pidA), "its game stays as the one that is kept ready");
            var after = await a2.Call("look", new JsonObject());
            Check(after.IsError && Text(after).Contains("join"), "after leaving, tools say to join again");
            // now there is room: the third agent joins (a join the server refuses leaves the body for the next one)
            var refused = await c.Call("join", new JsonObject { ["name"] = "Refused" });
            Check(refused.IsError && Text(refused).Contains("said no"), "a refused join says why");
            var jc = await c.Call("join", new JsonObject { ["name"] = "Hazel" });
            Check(!jc.IsError, "with room again the next agent joins: " + Text(jc));
            Check((await c.Call("look", new JsonObject())).Structured?["pid"]?.GetValue<int>() == pidA, "in the game that was kept ready");
            Check(jc.Structured?["notebook"] == null, "an empty notebook is not brought up");
            var who = await c.Call("who", new JsonObject());
            Check(who.Structured?["agents"] is JsonArray wa && wa.Count == 2, "who lists the agents playing");
            Check(who.Structured?["agents"] is JsonArray wc && wc.All(x => x?["chat_waiting"]?.GetValue<int>() == 0), "who says how much chat waits for each idle body: " + who.Structured?.ToJsonString());

            // the end of a session (DELETE) sends its player home
            int pidB = lb.Structured?["pid"]?.GetValue<int>() ?? 0;
            await b.Close();
            await Task.Delay(800);
            Check(AliveProcess(pidB), "the second agent's game is kept ready in its turn");
            await c.Close();
            await Task.Delay(800);
            Check(new[] { pidA, pidB }.Count(AliveProcess) == 1, "no more are kept than Spares says");
        }
        finally
        {
            gw.Stop();
            await Task.Delay(800);
            foreach (var l in log) if (Environment.GetEnvironmentVariable("AGENTTEST_LOG") != null) Console.WriteLine(l);
            try { Directory.Delete(dir, true); } catch { }
        }
        var leftover = System.Diagnostics.Process.GetProcesses().Count(p => { try { return p.ProcessName == Path.GetFileNameWithoutExtension(Environment.ProcessPath) && p.Id != Environment.ProcessId; } catch { return false; } });
        Check(leftover == 0, $"no agent games left running after the gateway stops ({leftover})");
    }

    /// <summary>Several agents' games in one program (agent_another).</summary>
    static async Task Together()
    {
        string dir = Path.Combine(Path.GetTempPath(), "hw-agenttest-together-" + Environment.ProcessId);
        var log = new System.Collections.Concurrent.ConcurrentQueue<string>();
        // (the fake takes three of them: the fourth has to go elsewhere)
        var gw = new AgentGateway(new GatewayOptions { Port = FreePort(), JoinAddress = "127.0.0.1:7999", GameExe = Environment.ProcessPath, MaxAgents = 6, Spares = 0, PerProgram = 4, Dir = dir, Log = log.Enqueue });
        Check(gw.Start() == null, "a gateway with several games to a program starts");
        try
        {
            async Task<(McpClient C, int Pid, int Game, string Said)> Come(string name)
            {
                var c = new McpClient(gw.Url, null);
                await c.Initialize();
                var j = await c.Call("join", new JsonObject { ["name"] = name });
                if (j.IsError) return (c, 0, 0, Text(j));
                var l = (await c.Call("look", new JsonObject())).Structured;
                return (c, l["pid"].GetValue<int>(), l["game"].GetValue<int>(), l["me"].GetValue<string>());
            }
            var all = await Task.WhenAll(new[] { "Ash", "Birch", "Cedar" }.Select(Come));
            Check(all.All(x => x.Pid != 0 && x.Pid == all[0].Pid), "three agents who come at once share a program: " + string.Join(", ", all.Select(x => $"{x.Said} {x.Pid}/{x.Game}")));
            Check(all.Select(x => x.Game).Distinct().Count() == 3 && all.Select(x => x.Said).Order().SequenceEqual(new[] { "Ash", "Birch", "Cedar" }), "and each has a game of their own in it");
            int pid = all[0].Pid;
            string inner = null;
            try { await all[0].C.Call("agent_another", new JsonObject { ["port"] = FreePort() }); } catch (McpToolException x) { inner = x.Message; }
            Check(inner?.Contains("unknown") == true, "an agent cannot use the gateway's own tools: " + inner);
            var d = await Come("Dogwood");
            Check(d.Pid != 0 && d.Pid != pid && d.Said == "Dogwood", $"a program that takes no more: the next has one of its own ({d.Said})");
            // one goes home: the others play on, and the next to come gets that body
            await all[1].C.Call("leave", new JsonObject());
            await Task.Delay(300);
            Check(AliveProcess(pid) && (await all[0].C.Call("look", new JsonObject())).Structured?["me"]?.GetValue<string>() == all[0].Said, "when one leaves the others of its program play on");
            var e = await Come("Elder");
            Check(e.Pid == pid && e.Game == all[1].Game && e.Said == "Elder", $"who comes next has the body that came home ({e.Said} in {e.Pid}/{e.Game})");
            await d.C.Close();
            await Task.Delay(500);
            Check(!AliveProcess(d.Pid) && AliveProcess(pid), "a program nobody plays in any more ends, the other one does not");
            // all of them go: so does their program
            foreach (var c in new[] { all[0].C, all[2].C, e.C }) await c.Call("leave", new JsonObject());
            await Task.Delay(500);
            Check(!AliveProcess(pid), "the last one home ends the program");
            // a program that stops takes its players along; they are told, and may come back
            var f = await Come("Fir"); var g = await Come("Gorse");
            Check(f.Pid != 0 && f.Pid == g.Pid, "two more in a new program");
            System.Diagnostics.Process.GetProcessById(f.Pid).Kill();
            await Task.Delay(300);
            var gone = await g.C.Call("look", new JsonObject());
            Check(gone.IsError && Text(gone).Contains("join again"), "a program that stops: its players are told to join again: " + Text(gone));
            var h = await g.C.Call("join", new JsonObject { ["name"] = "Gorse" });
            Check(!h.IsError, "and they can: " + Text(h));
            // one that no longer answers is stuck, and its whole program with it
            var mute = await Come("Mute");
            await mute.C.Call("leave", new JsonObject());
            await Task.Delay(300);
            Check(mute.Pid != 0 && !AliveProcess(mute.Pid), "a game that does not let its player go is stopped");
        }
        finally
        {
            gw.Stop();
            if (Environment.GetEnvironmentVariable("AGENTTEST_LOG") != null) foreach (var l in log) Console.WriteLine(l);
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    static bool AliveProcess(int pid)
    {
        if (pid == 0) return false;
        try { return !System.Diagnostics.Process.GetProcessById(pid).HasExited; } catch { return false; }
    }
}
