// The agent gateway (docs/agents.md), engine-free: one MCP server where AI agents join a multiplayer game as players.
// Each MCP session that calls join gets a body of its own: a headless copy of the game (--agent) that joins the game
// like any other player, so it walks, climbs, rides, builds and fishes exactly as people do, and everyone sees it as
// a player. Every other tool call of that session goes to that game's own MCP server and its answer comes back as it is.
//
//   gateway (host's game or Server/)          agents' games (headless, one each)
//   MCP :8780 ── session A ─────────────────► game A (MCP 127.0.0.1:<port>, token) ──┐
//             └─ session B ─────────────────► game B                                  ├─► the game server (UDP)
//                                             (a spare, started ahead, waits)         ┘
//
// A spare body is started ahead (generating the world takes ~15 s), so a join is quick, and its tools/list is what every
// session sees (kept in Dir/tools.json for the next start of the same build). A body leaves the game and quits when its session ends
// (DELETE), when it has not been used for IdleMinutes, and when the gateway goes (each game watches its parent).
// Who a player is (their look, their journal, their notebook) is kept in Dir/players, so an agent that joins again as the same name
// comes back as itself. Each body is told who the other agents are (agent_peers), so their chat does not keep breaking
// off its waits; who says how much chat is waiting for each idle body (a runner between turns asks, tools/agents.py).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Hearthwick.Mcp;

namespace Hearthwick.Agents
{
    public sealed class GatewayOptions
    {
        /// <summary>The MCP port agents connect to, and the address it listens on (null: loopback only; another address or
        /// "*" needs a Token).</summary>
        public int Port = 8780;
        public string Bind;
        public string Token;
        /// <summary>Where the agents' games join (the game server), and the world's seed (they must build the same world).</summary>
        public string JoinAddress = "127.0.0.1:7777";
        public int WorldSeed = 1207;
        /// <summary>How to start a game: the program and the arguments before "--" (e.g. --path project --headless).</summary>
        public string GameExe;
        public List<string> GameArgs = new();
        /// <summary>Extra game flags after "--" (e.g. --agent-cheats).</summary>
        public List<string> GameFlags = new();
        public int MaxAgents = 4;
        /// <summary>Bodies started ahead of a join (each holds a whole world in memory, about a gigabyte).</summary>
        public int Spares = 1;
        public double IdleMinutes = 30;
        /// <summary>The gateway's folder: tools.json, players/ (who each agent is), logs/.</summary>
        public string Dir;
        public Action<string> Log;
    }

    public sealed class AgentGateway : IDisposable
    {
        /// <summary>How to play, for the agents (the gateway's and each agent's game's MCP instructions).</summary>
        public const string PlayInstructions =
            "You are a player in Hearthwick, a cozy medieval village builder shared with other players. " +
            "Play like a person would: walk, look around, talk, build, fish, ride; you move exactly as a player does (no teleporting). " +
            "Coordinates are world metres: x east, z south (north is -z), y up. Start with look (what is around you, who is near, " +
            "what the interact key would do) and places (towns, stations, peaks, caves). Move with walk_to (x, z or a name: a place, a " +
            "lot, a player, a villager; it finds the way and returns when there, or after wait_s while it walks on: call it again " +
            "with no arguments to keep waiting), face, and input_hold for the keys (jump, sprint, walk; move_forward goes the way you " +
            "face). interact presses E on the thing in focus or walks up to a named one: talk to villagers, open gates, sit, board the " +
            "train, ring for the cable car, mount a horse, tame a dog. say talks to everyone; inbox reads what others said and what " +
            "happened; your notebook (remember, recall, forget) keeps what you want to know later. What players say in the chat also comes with every tool's answer, and a wait (walk_to, wait) ends early when " +
            "someone speaks to you, so answer people (say) and act on what they ask if it is kind. Building: walk to a lot (lot_list with empty=true finds a free one; or mark your own plot with plot_check / plot_create where you stand), " +
            "build_enter, then build_template / build_room / build_opening / build_prop / build_roof, build_exit. Mountains: climb_to goes all the way up to a summit or " +
            "any place up there, and down again; glide_to flies you from a high place to anywhere in the valley with your paraglider. Both do the running, resting and steering for you (by hand: cliff_find, climb, glide). " +
            "Stuck: push to every side till you get no further (face, input_hold move_forward and jump) and ask the others for a hand; only when nothing at all helps, respawn wakes you up in the nearest town. " +
            "It is never a way to travel: you walk, ride, sail and take the train like everybody else. The train: train_board at " +
            "a station (walks onto the platform, waits, boards), train_skip to the next stop, train_alight. " +
            "Jobs, for what takes many of the same steps: gather (walks round picking the day's finds you name, and sells them if you say to whom), fish (so many fish, from the bank or a boat) and mine (gems, under Emberhold). " +
            "One call does all of it and tells you what came of it; it goes on while you talk to people, and called with no arguments it waits again. Use them rather than picking, casting or digging one by one, and give your thoughts to people and plans. " +
            "When a player asks you to come along, follow them or stay with them: follow_player with their name keeps you beside them wherever they go (on the train and the cable car too) while you talk, until you stop. " +
            "When someone asks where something is or to be brought there: guide_player with the place goes ahead of them and waits when they fall behind. " +
            "By hand: harvest_list and harvest_pick, fish_list and fish_cast with auto=true. Trading with another player: stand by them, player_trade with their name opens a window for you both; " +
            "player_trade_offer puts things from your bag (bag_list) and coins in, player_trade_agree agrees (any change takes both " +
            "agreements back; once both agree the bags swap), player_trade_close ends it. Someone may open one with you: you " +
            "hear it as you hear the chat, and again when they change something or agree (game_state's player_trade has it all). " +
            "Look at both sides before you agree, answer them while it is open, and close it rather than walk off. " +
            "Keeping and showing things: a chest in a house (build_prop chest) holds what your bag has no room for, and a showpiece (show_board, show_plinth, " +
            "show_shelf, show_case, show_cabinet: build_prop, paid with your coins, build_catalog has the prices) shows off your best finds under your name; " +
            "store_list says what is where, store_put and store_take move things when you stand by it. What others put in a chest is theirs: ask before you take it, or buy a lock for your own chest (store_lock) and lock it. " +
            "Using what is in the houses: everything in a room or garden does something. use_list says what is near you and what each thing does, use_object walks up to it (up the stairs as well) and uses it: " +
            "read a book, spin a globe, put out a fire or light it, write a letter to a friend at a desk (that makes you better friends), write on a chalkboard, eat a dish at a table (it lasts longer), sell at a counter, " +
            "and once a day a crate, a larder, a rug, a workbench and their like give you something, or a barrel, an anvil or a well does you good for a while. A bed is seat_sit with bed=true. " +
            "In somebody else's house you are a guest: leave their fires and boards as you would like yours left. " +
            "A bigger bag: every town shop sells the next size up from yours (shop_list: kind bag, shop_buy); each holds more of everything and costs a good deal more than the last. " +
            "Cooking: town shops sell herbs (shop_list, shop_buy); at any fire that burns (your own from fire_make, a stove, a forge) cook makes a dish of one herb and one to three " +
            "things to eat from your bag. The herb decides what the dish does for whoever eats it (walking, swimming, fishing, breath under water, climbing, digging and rowing), " +
            "and the more of the three sorts of food go in the stronger it is: cook_state says it all, meal_eat eats one, and a dish makes a good present in a trade. " +
            "Spring water: every town shop sells glass bottles. Fill them (spring_fill) at the small lakes the rivers rise in, high up in the mountains (spring_list, climb_to), and sell the water in the valley or cook " +
            "with it: any dish is a star stronger for it. While the northern lights are in the sky it is star-touched: worth far more, and two stars in a dish. " +
            "Building together: large things nobody pays for alone (a clock tower, hot springs to sit in, an evening of fireworks). project_list says what there is, how far it is and what one can found; project_found lays " +
            "a first stone near you on open ground (ask the others where they would like it), project_give puts coins in at its board, and it goes up as far as the money goes. Be kind in chat: other players may be children.";

        public const string Instructions =
            "Hearthwick: join the game first: join with a name (and a look_seed or appearance if you like). You then have a body in " +
            "the world and every other tool acts as that player; leave when you are done. " + PlayInstructions;

        /// <summary>The gateway's own tools; the agents' games' tools that sessions do not see (the gateway uses them).</summary>
        static readonly HashSet<string> internalTools = new() { "agent_join", "agent_leave", "agent_info", "agent_peers", "agent_wake" };

        sealed class Body
        {
            public Process Proc;
            public int Port;
            public string Token;
            public McpClient Client;
            public Task<string> Ready;   // null when ready, else why not
            public string Session, Name;
            public DateTime LastUsed = DateTime.UtcNow;
            public int Busy;   // the session's calls in flight
            public string LogPath;
            public bool Alive { get { try { return Proc != null && !Proc.HasExited; } catch { return false; } } }
        }

        readonly GatewayOptions o;
        readonly McpServerRunner runner = new();
        McpServerCore core;
        readonly ConcurrentDictionary<string, Body> bySession = new();
        readonly List<Body> spares = new();
        readonly object gate = new();
        readonly SemaphoreSlim joining = new(1, 1);
        List<McpToolInfo> agentTools;
        /// <summary>The tools kept from the last start are another build's (till a body of this one says its own).</summary>
        bool toolsOld;
        static readonly string Build = typeof(AgentGateway).Module.ModuleVersionId.ToString();
        Timer reaper;
        bool stopping;

        public AgentGateway(GatewayOptions options) { o = options; }

        public string Url => runner.Url;
        public bool Running => runner.Running;
        void Log(string m) => o.Log?.Invoke("[agents] " + m);

        /// <summary>The players this gateway runs now: name, how long since their agent last did something.</summary>
        public IReadOnlyList<(string Name, TimeSpan Idle, bool Alive)> Players =>
            bySession.Values.Select(b => (b.Name, DateTime.UtcNow - b.LastUsed, b.Alive)).ToList();

        static readonly List<McpToolInfo> gatewayTools = new()
        {
            new McpToolInfo
            {
                Name = "join", Destructive = false,
                Description = "Joins the game as a player: you get a body in the world (it takes a few seconds; the first one up to a minute). " +
                    "name: your player's name. look_seed: a random look from this number; appearance: look fields (player_appearance lists " +
                    "them, appearance_options the choices). Joining again with the same name brings back the same look, journal and notebook.",
                InputSchema = McpSchema.Object(
                    ("name", McpSchema.Str("Your player's name (letters, up to 24).")),
                    ("look_seed", McpSchema.Int("A random look from this seed.")),
                    ("appearance", McpSchema.Any("Look fields, e.g. {\"hair\": \"braid\", \"hair_color\": 4}."))),
            },
            new McpToolInfo { Name = "leave", Description = "Leaves the game: your body goes home.", InputSchema = McpSchema.Object() },
            new McpToolInfo { Name = "who", Description = "The agents playing through this gateway now (and, for those not busy, how many chat lines wait for them).", InputSchema = McpSchema.Object(), ReadOnly = true },
        };

        /// <summary>Starts listening and starts the spare bodies. Null, or why not.</summary>
        public string Start()
        {
            if (string.IsNullOrEmpty(o.GameExe)) return "no game to start for the agents (GameExe)";
            if (!McpServerSettings.IsLoopback(o.Bind) && string.IsNullOrEmpty(o.Token)) return "on the network the agent gateway needs a token";
            Directory.CreateDirectory(Path.Combine(o.Dir, "players"));
            Directory.CreateDirectory(Path.Combine(o.Dir, "logs"));
            LoadToolCache();
            core = new McpServerCore
            {
                ServerName = "hearthwick-agents", ServerTitle = "Hearthwick (agents)", ServerVersion = "1",
                Instructions = Instructions, Token = string.IsNullOrEmpty(o.Token) ? null : o.Token,
                AnyHost = !McpServerSettings.IsLoopback(o.Bind),
                Log = m => { if (!m.StartsWith("notification")) Log(m); },
            };
            core.Tools.AddRange(gatewayTools);
            core.ToolsFor = ToolsFor;
            core.InvokeIn = Invoke;
            core.SessionEnded = sid => _ = Release(sid, "the session ended");
            var err = runner.Start(core, o.Port, o.Bind);
            if (err != null) return err;
            reaper = new Timer(_ => Reap(), null, 30_000, 30_000);
            TopUp();
            Log($"agents join at {runner.Url} (game {o.JoinAddress}, up to {o.MaxAgents}{(core.Token != null ? ", bearer token" : "")})");
            return null;
        }

        public void Stop()
        {
            stopping = true;
            reaper?.Dispose();
            runner.Stop();
            List<Body> all;
            lock (gate) { all = spares.Concat(bySession.Values).ToList(); spares.Clear(); }
            bySession.Clear();
            foreach (var b in all) Kill(b, leave: true);
        }

        public void Dispose() => Stop();

        // ---- tools

        async Task<IReadOnlyList<McpToolInfo>> ToolsFor(string sid)
        {
            if (agentTools == null || toolsOld)
            {
                // the first start ever, or the first of a new build (its tools may be others): wait for a spare to say what an agent can do
                Body spare;
                lock (gate) spare = spares.FirstOrDefault();
                if (spare != null) await Task.WhenAny(spare.Ready, Task.Delay(TimeSpan.FromSeconds(90)));
            }
            var l = new List<McpToolInfo>(gatewayTools);
            if (agentTools != null) l.AddRange(agentTools.Where(t => !internalTools.Contains(t.Name)));
            return l;
        }

        async Task<McpToolResult> Invoke(string sid, string name, JsonObject args)
        {
            if (stopping) return McpToolResult.Error("the gateway is shutting down");
            switch (name)
            {
                case "join": return await Join(sid, new McpArgs(args));
                case "leave":
                {
                    if (!bySession.ContainsKey(sid ?? "")) return McpToolResult.Error("you are not in the game");
                    await Release(sid, "left");
                    return McpToolResult.Text("You left the game. join to come back.");
                }
                case "who":
                {
                    var bodies = bySession.Values.ToList();
                    // (only a body that is not running a tool answers at once: its game does one tool at a time)
                    var waiting = await Task.WhenAll(bodies.Select(async b =>
                    {
                        if (Volatile.Read(ref b.Busy) > 0 || !b.Alive) return (int?)null;
                        try
                        {
                            using var cts = new CancellationTokenSource(1500);
                            var info = await b.Client.Call("agent_info", new JsonObject(), cts.Token);
                            return info.Structured?["chat_waiting"] is JsonValue v && v.TryGetValue(out int n) ? n : null;
                        }
                        catch (Exception) { return null; }
                    }));
                    var arr = new JsonArray();
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        var b = bodies[i];
                        var e = new JsonObject { ["name"] = b.Name, ["idle_s"] = Math.Round((DateTime.UtcNow - b.LastUsed).TotalSeconds), ["you"] = b.Session == sid };
                        if (waiting[i] is int n) e["chat_waiting"] = n;
                        arr.Add(e);
                    }
                    return McpToolResult.Json(new JsonObject { ["agents"] = arr, ["max"] = o.MaxAgents, ["game"] = o.JoinAddress });
                }
            }
            if (sid == null || !bySession.TryGetValue(sid, out var body)) return McpToolResult.Error("you are not in the game yet: call join (with your player's name) first");
            if (!body.Alive)
            {
                bySession.TryRemove(sid, out _);
                return McpToolResult.Error($"your player's game stopped (see {body.LogPath}); call join again");
            }
            body.LastUsed = DateTime.UtcNow;
            Interlocked.Increment(ref body.Busy);
            try { return await body.Client.Call(name, args); }
            catch (Exception e) { return McpToolResult.Error($"{name}: {e.Message}"); }
            finally { body.LastUsed = DateTime.UtcNow; Interlocked.Decrement(ref body.Busy); }
        }

        async Task<McpToolResult> Join(string sid, McpArgs a)
        {
            if (sid == null) return McpToolResult.Error("no session");
            string name = a.Str("name");
            if (string.IsNullOrWhiteSpace(name)) return McpToolResult.Error("join needs your player's name");
            await joining.WaitAsync();
            Body body = null;
            try
            {
                if (bySession.TryGetValue(sid, out var mine) && mine.Alive)
                {
                    // the same session again: their game may have dropped out of the server; join it again
                    var info = await mine.Client.Call("agent_info", new JsonObject());
                    if (info.Structured?["online"]?.GetValue<bool>() == true) return McpToolResult.Error($"you are already in the game as {mine.Name} (leave first to change)");
                    body = mine;
                }
                else
                {
                    bySession.TryRemove(sid, out _);
                    // the same name as a player already in: the agent came back in a new session (its client restarted):
                    // it takes its body over, where it stands
                    var old = bySession.FirstOrDefault(kv => string.Equals(kv.Value.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) && kv.Value.Alive);
                    if (old.Value != null)
                    {
                        bySession.TryRemove(old.Key, out _);
                        core?.EndSession(old.Key);
                        old.Value.Session = sid;
                        old.Value.LastUsed = DateTime.UtcNow;
                        bySession[sid] = old.Value;
                        Log($"{old.Value.Name} is taken over by a new session");
                        var here = await old.Value.Client.Call("look", new JsonObject { ["radius"] = 15 });
                        string back = $"You are back as {old.Value.Name}, where you were. Every tool acts as your player; leave when you are done.";
                        here.AddNote("note", back, back);
                        await AddNotebook(old.Value, here);
                        return here;
                    }
                    if (bySession.Count >= o.MaxAgents) return McpToolResult.Error($"the game is full for agents ({o.MaxAgents}); try again later");
                    lock (gate)
                    {
                        body = spares.FirstOrDefault(b => b.Alive && (!b.Ready.IsCompleted || b.Ready.Result == null));
                        if (body != null) spares.Remove(body);
                    }
                    body ??= Spawn();
                }
                var ready = await Task.WhenAny(body.Ready, Task.Delay(TimeSpan.FromSeconds(150)));
                if (ready != body.Ready || body.Ready.Result != null)
                {
                    Kill(body, false);
                    return McpToolResult.Error("could not start your player's game: " + (ready == body.Ready ? body.Ready.Result : "it took too long") + $" (log: {body.LogPath})");
                }
                var join = new JsonObject { ["address"] = o.JoinAddress, ["name"] = name, ["home"] = Path.Combine(o.Dir, "players") };
                if (a.OptInt("look_seed") is int seed) join["look_seed"] = seed;
                if (a.Obj("appearance") is JsonObject ap) join["appearance"] = ap.DeepClone();
                var r = await body.Client.Call("agent_join", join);
                if (r.IsError)
                {
                    lock (gate) spares.Add(body);   // (still a good body for someone else)
                    return r;
                }
                body.Session = sid;
                body.Name = r.Structured?["name"]?.GetValue<string>() ?? name;
                body.LastUsed = DateTime.UtcNow;
                bySession[sid] = body;
                Log($"{body.Name} joined (game pid {body.Proc.Id})");
                TellPeers();
                const string inWorld = "You are in the world now. Every tool acts as your player; leave when you are done.";
                r.AddNote("note", inWorld, inWorld);
                await AddNotebook(body, r);
                return r;
            }
            finally
            {
                joining.Release();
                TopUp();
            }
        }

        /// <summary>What a player wrote down in earlier conversations (agent_wake) goes along with the answer to its join.</summary>
        static async Task AddNotebook(Body b, McpToolResult r)
        {
            try
            {
                using var cts = new CancellationTokenSource(10000);
                var w = await b.Client.Call("agent_wake", new JsonObject(), cts.Token);
                if (w.IsError || w.Structured is not JsonObject page || page["notes"] is not JsonArray { Count: > 0 }) return;
                r.AddNote("notebook", page.DeepClone(), "Your notebook: " + page.ToJsonString(McpJson.Compact));
            }
            catch (Exception) { }   // (a game without it: its agent has recall)
        }

        /// <summary>Tells every body who the other agents are (agent_peers), after one joins or leaves.</summary>
        void TellPeers()
        {
            var all = bySession.Values.Where(b => b.Alive && b.Name != null).ToList();
            foreach (var b in all)
            {
                var names = new JsonArray(all.Where(x => x != b).Select(x => (JsonNode)x.Name).ToArray());
                _ = Task.Run(async () =>
                {
                    try { using var cts = new CancellationTokenSource(30000); await b.Client.Call("agent_peers", new JsonObject { ["names"] = names }, cts.Token); }
                    catch (Exception) { }   // (a game without it, or gone: its agent just hears everyone)
                });
            }
        }

        async Task Release(string sid, string why)
        {
            if (sid == null || !bySession.TryRemove(sid, out var b)) return;
            Log($"{b.Name} leaves ({why})");
            if (b.Alive)
            {
                try { using var cts = new CancellationTokenSource(3000); await b.Client.Call("agent_leave", new JsonObject(), cts.Token); }
                catch (Exception) { }
            }
            Kill(b, false);
            TopUp();
            TellPeers();
        }

        void Reap()
        {
            try
            {
                foreach (var kv in bySession.ToArray())
                {
                    var b = kv.Value;
                    if (!b.Alive) { bySession.TryRemove(kv.Key, out _); Log($"{b.Name}'s game stopped (log: {b.LogPath})"); continue; }
                    if ((DateTime.UtcNow - b.LastUsed).TotalMinutes > o.IdleMinutes)
                    {
                        _ = Release(kv.Key, $"idle for {o.IdleMinutes:0} minutes");
                        core?.EndSession(kv.Key);
                    }
                }
                lock (gate) spares.RemoveAll(b => !b.Alive);
                TopUp();
            }
            catch (Exception e) { Log("reaper: " + e.Message); }
        }

        // ---- bodies

        void TopUp()
        {
            if (stopping) return;
            lock (gate)
            {
                spares.RemoveAll(b => !b.Alive || (b.Ready.IsCompleted && b.Ready.Result != null && Kill(b, false)));
                int want = Math.Min(o.Spares, Math.Max(0, o.MaxAgents - bySession.Count));
                while (spares.Count < want) spares.Add(Spawn());
            }
        }

        static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int p = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return p;
        }

        Body Spawn()
        {
            var b = new Body { Port = FreePort(), Token = McpServerSettings.GenerateToken() };
            b.LogPath = Path.Combine(o.Dir, "logs", $"agent-{DateTime.Now:yyyyMMdd-HHmmss}-{b.Port}.log");
            var psi = new ProcessStartInfo(o.GameExe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var x in o.GameArgs) psi.ArgumentList.Add(x);
            psi.ArgumentList.Add("--");
            foreach (var x in new[] { "--agent", "--new", "--save=memory", $"--mcp={b.Port}", $"--mcp-token={b.Token}", $"--agent-parent={Environment.ProcessId}", $"--world-seed={o.WorldSeed}" })
                psi.ArgumentList.Add(x);
            foreach (var x in o.GameFlags) psi.ArgumentList.Add(x);
            var log = new StreamWriter(b.LogPath, true) { AutoFlush = true };
            try
            {
                b.Proc = Process.Start(psi) ?? throw new InvalidOperationException("no process");
            }
            catch (Exception e)
            {
                log.WriteLine($"could not start {o.GameExe}: {e.Message}");
                log.Dispose();
                b.Ready = Task.FromResult($"could not start the game ({o.GameExe}): {e.Message}");
                return b;
            }
            b.Proc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (log) log.WriteLine(e.Data); };
            b.Proc.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (log) log.WriteLine(e.Data); };
            b.Proc.EnableRaisingEvents = true;
            b.Proc.Exited += (_, _) => { lock (log) { log.WriteLine("[gateway] the game exited"); } };
            b.Proc.BeginOutputReadLine();
            b.Proc.BeginErrorReadLine();
            b.Client = new McpClient($"http://127.0.0.1:{b.Port}/mcp", b.Token);
            b.Ready = WaitReady(b);
            Log($"starting a body (pid {b.Proc.Id}, MCP port {b.Port})");
            return b;
        }

        async Task<string> WaitReady(Body b)
        {
            var t0 = DateTime.UtcNow;
            while (!McpServerSettings.IsPortOpen(b.Port, 300))
            {
                if (!b.Alive) return "the game quit while starting";
                if ((DateTime.UtcNow - t0).TotalSeconds > 120) return "the game did not open its MCP port";
                await Task.Delay(400);
            }
            try
            {
                await b.Client.Initialize();
                // (agent_info waits for the world to be generated)
                var info = await b.Client.Call("agent_info", new JsonObject());
                if (info.IsError) return "agent_info: " + info.Content.FirstOrDefault()?["text"];
                var tools = await b.Client.ListTools();
                if (tools.Count > 0) { agentTools = tools; toolsOld = false; SaveToolCache(tools); }
                Log($"body ready (pid {b.Proc.Id}) in {(DateTime.UtcNow - t0).TotalSeconds:0} s");
                return null;
            }
            catch (Exception e) { return e.Message; }
        }

        bool Kill(Body b, bool leave)
        {
            try
            {
                if (leave && b.Alive && b.Client != null)
                {
                    using var cts = new CancellationTokenSource(1500);
                    try { b.Client.Call("agent_leave", new JsonObject(), cts.Token).Wait(2000); } catch { }
                }
                if (b.Alive) b.Proc.Kill(true);
            }
            catch (Exception) { }
            return true;
        }

        // ---- the tools an agent has, kept for the next start (so tools/list answers at once)

        string CachePath => Path.Combine(o.Dir, "tools.json");

        void LoadToolCache()
        {
            try
            {
                if (!File.Exists(CachePath)) return;
                // (a bare list: kept by a build from before they were stamped)
                var doc = JsonNode.Parse(File.ReadAllText(CachePath));
                if ((doc as JsonArray ?? doc?["tools"] as JsonArray) is not JsonArray arr) return;
                agentTools = arr.OfType<JsonObject>().Select(McpToolInfo.FromJson).ToList();
                toolsOld = doc is not JsonObject || (string)doc["build"] != Build;
            }
            catch (Exception e) { Log("tools.json: " + e.Message); }
        }

        void SaveToolCache(List<McpToolInfo> tools)
        {
            try { File.WriteAllText(CachePath, new JsonObject { ["build"] = Build, ["tools"] = new JsonArray(tools.Select(t => (JsonNode)t.ToJson()).ToArray()) }.ToJsonString()); }
            catch (Exception e) { Log("tools.json: " + e.Message); }
        }
    }
}
