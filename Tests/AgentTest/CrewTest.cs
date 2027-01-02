// Checks of the game's own AI players (Scripts/Agents/Crew, docs/agents.md) with a fake Claude Code: this program again, started as
// `claude` is (auth status / auth login / -p ...). It keeps who is signed in in a file, joins over MCP with the token it was given, and does
// as the words "act:..." in the folder's acts file say: be used up to a limit, be long, fail.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Hearthwick.Agents;
using Hearthwick.Agents.Crew;
using Hearthwick.Mcp;

static class CrewTest
{
    static string Home => Environment.GetEnvironmentVariable("FAKE_CLAUDE_DIR");
    static string Acts => File.Exists(Path.Combine(Home, "acts")) ? File.ReadAllText(Path.Combine(Home, "acts")) : "";

    /// <summary>Somebody speaks to them (the file chat is there), till they look.</summary>
    public static bool ChatWaits => Home != null && File.Exists(Path.Combine(Home, "chat"));

    // ---------------------------------------------------------------- the fake

    public static bool IsClaude(string[] args) => args.Length > 0 && args[0] is "auth" or "-p";

    public static int FakeClaude(string[] args)
    {
        string signed = Path.Combine(Home, "signed_in");
        if (args[0] == "auth")
        {
            if (args[1] == "status")
            {
                bool plan = File.Exists(signed), key = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"));
                var o = new JsonObject { ["loggedIn"] = plan || key, ["authMethod"] = key ? "api_key" : plan ? "claude.ai" : "none" };
                if (plan && !key) o["subscriptionType"] = "max";
                Console.WriteLine(o.ToJsonString());
                return plan || key ? 0 : 1;
            }
            Console.WriteLine("Opening browser to sign in...");
            Thread.Sleep(600);
            if (Acts.Contains("act:never")) Thread.Sleep(60000);
            File.WriteAllText(signed, "");
            return 0;
        }
        string Of(string n) => args[Array.IndexOf(args, n) + 1];
        File.AppendAllText(Path.Combine(Home, "runs"), $"{Environment.ProcessId} {Of("--model")} key={Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")}\n");
        File.Copy(Of("--system-prompt-file"), Path.Combine(Home, "system.txt"), true);
        var server = JsonNode.Parse(File.ReadAllText(Of("--mcp-config")))["mcpServers"]["hearthwick"];
        string auth = (string)server["headers"]?["Authorization"];
        void Out(JsonObject o) { lock (Console.Out) { Console.Out.Write(o.ToJsonString() + "\n"); Console.Out.Flush(); } }
        if (Acts.Contains("act:broken")) { Console.Error.WriteLine("no such model"); return 1; }
        var mcp = new McpClient((string)server["url"], auth?["Bearer ".Length..]);
        mcp.Initialize().Wait();
        int tools = mcp.ListTools().Result.Count, n = 0;
        string sid = Guid.NewGuid().ToString();
        double cost = 0;
        while (Console.In.ReadLine() is { } line)
        {
            var msg = (JsonObject)JsonNode.Parse(line)["message"];
            string text = (string)msg["content"];
            Out(new JsonObject { ["type"] = "system", ["subtype"] = "init", ["session_id"] = sid, ["model"] = Of("--model"), ["tools"] = new JsonArray(Enumerable.Range(0, tools).Select(i => (JsonNode)i).ToArray()) });
            Out(new JsonObject { ["type"] = "user", ["isReplay"] = true, ["message"] = msg.DeepClone() });
            if (text.Contains("Someone is talking to you")) File.Delete(Path.Combine(Home, "chat"));
            File.AppendAllText(Path.Combine(Home, "heard"), $"{Environment.ProcessId} {text.Replace('\n', ' ')}\n");
            int ctx = Acts.Contains("act:long") && n > 0 ? 120000 : 50000;
            JsonObject Say(params JsonNode[] blocks) => new()
            {
                ["type"] = "assistant",
                ["message"] = new JsonObject { ["id"] = $"m{Environment.ProcessId}-{n++}", ["content"] = new JsonArray(blocks), ["usage"] = new JsonObject { ["input_tokens"] = 3, ["cache_read_input_tokens"] = ctx - 1003, ["cache_creation_input_tokens"] = 1000 } },
            };
            void Call(string tool, JsonObject a)
            {
                string id = $"t{n}";
                Out(Say(new JsonObject { ["type"] = "tool_use", ["id"] = id, ["name"] = "mcp__hearthwick__" + tool, ["input"] = a.DeepClone() }));
                McpToolResult r;
                try { r = mcp.Call(tool, a).Result; } catch (Exception e) { r = McpToolResult.Error(e.Message); }
                Out(new JsonObject { ["type"] = "user", ["message"] = new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "tool_result", ["tool_use_id"] = id, ["is_error"] = r.IsError, ["content"] = new JsonArray(r.Content.Select(c => c.DeepClone()).ToArray()) }) } });
            }
            if (text.Contains("join as ") || text.Contains("Join as "))
                Call("join", new JsonObject { ["name"] = text[(text.IndexOf("oin as ") + 7)..].Split(' ', ',')[0] });
            else if (text.Contains("call leave")) Call("leave", new JsonObject());
            else if (Acts.Contains("act:busy")) for (int i = 0; i < 20; i++) { Call("look", new JsonObject()); Thread.Sleep(100); }
            else if (Acts.Contains("act:talk")) Call("say", new JsonObject { ["text"] = new string('a', 90) });
            else Call("look", new JsonObject());
            Out(Say(new JsonObject { ["type"] = "text", ["text"] = text.Contains("A voice speaks") ? "To the voice: I hear you." : "A fine day it was." }));
            if (Acts.Contains("act:used"))
                Out(new JsonObject { ["type"] = "rate_limit_event", ["rate_limit_info"] = new JsonObject { ["status"] = "allowed", ["unifiedWindows"] = new JsonObject { ["five_hour"] = new JsonObject { ["utilization"] = 0.93, ["status"] = "allowed_warning", ["resetsAt"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600 } } } });
            cost += 0.4;
            Out(new JsonObject { ["type"] = "result", ["is_error"] = false, ["num_turns"] = 2, ["duration_ms"] = 100, ["total_cost_usd"] = cost, ["usage"] = new JsonObject { ["output_tokens"] = 50 } });
        }
        mcp.Close().Wait();
        return 0;
    }

    // ---------------------------------------------------------------- the checks

    static async Task<bool> Until(Func<bool> what, double seconds = 15)
    {
        for (var end = DateTime.UtcNow.AddSeconds(seconds); DateTime.UtcNow < end; await Task.Delay(50))
            try { if (what()) return true; } catch (IOException) { }
        return false;
    }

    sealed class Desk : ICrew, ICrewClaude
    {
        public CrewBook Theirs = new();
        public ClaudeState State { get; set; } = ClaudeState.SignedIn;
        public string Plan => "Max";
        public bool PayPerUse => false;
        public string Trouble => null;
        public Task Look() => Task.CompletedTask;
        public void SignIn(bool console) { }
        public void Cancel() { }
        public ICrewClaude Claude => this;
        public CrewBook Book => Theirs.Clone();
        public int Revision { get; private set; }
        public void Edit(Action<CrewBook> change) { change(Theirs); Revision++; }
        public List<CrewStand> Stands() => Theirs.Seats.Select(s => new CrewStand(s, CrewMood.Home, new DateTime(2030, 1, 2, 3, 4, 5), "why", "said", 7, 0.25, 11, 12)).ToList();
        public bool Elsewhere => false;
        public string File => "/there/crew.json";
        public string FileTrouble => null;
        public double? Used => 0.5;
        public double Spent => 1.5;
        public void Whisper(string name, string words) { }
    }

    /// <summary>The page in a game that draws the player's own world: a copy of the crew there, which asks for what is done on it.</summary>
    static void Far(Action<bool, string> check)
    {
        var there = new Desk();
        there.Edit(b => b.Seats.Add(new CrewSeat { Name = "Teasel", Persona = "fond of fog", On = true }));
        long taken = 0;
        var asked = new List<JsonObject>();
        var far = new FarCrew(o => asked.Add((JsonObject)JsonNode.Parse(o.ToJsonString())));
        JsonObject Said() => (JsonObject)JsonNode.Parse(CrewDesk.Write(there, taken, new[] { "Teasel" }, 7.3).ToJsonString());
        far.Edit(b => b.Seats.Clear());
        check(asked.Count == 0 && far.Claude.State == ClaudeState.Looking, "far: nothing is changed before it is known who there is");
        far.Hear(Said());
        var s = far.Stands().Single();
        check(far.Book.ToJson().ToJsonString() == there.Book.ToJson().ToJsonString() && s.Seat.Persona == "fond of fog" && s.Until == new DateTime(2030, 1, 2, 3, 4, 5) && (s.Why, s.Said, s.Steps, s.Cost, s.Read, s.Written) == ("why", "said", 7, 0.25, 11L, 12L)
              && far.Claude.State == ClaudeState.SignedIn && far.Claude.Plan == "Max" && !far.Claude.PayPerUse && far.Used == 0.5 && far.Spent == 1.5 && far.FreeGb == 7.5 && far.Known("teasel") && !far.Known("Wren"), "far: the page shows what the world tells");
        var before = Said();
        far.Edit(b => b.Seats.Add(new CrewSeat { Name = "Wren" }));
        far.Hear(before);
        check(far.Book.Seats.Count == 2 && far.Stands().Count == 2 && (string)asked.Single()["do"] == "book", "far: a change shows at once, and what was told before it does not take it back");
        there.Edit(b => b.Take(CrewBook.Read((JsonObject)asked[0]["book"])));
        taken = (long)asked[0]["n"];
        far.Hear(Said());
        check(there.Theirs.Seats.Count == 2 && there.Theirs.Seats[1].Name == "Wren" && far.Book.ToJson().ToJsonString() == there.Book.ToJson().ToJsonString(), "far: the world takes the change, and both are the same");
        there.Edit(b => b.Seats.RemoveAt(0));
        far.Hear(Said());
        check(far.Stands().Single().Seat.Name == "Wren", "far: what is changed there comes here");
        far.Whisper("Wren", " "); far.Whisper("Wren", "psst"); far.Claude.SignIn(true);
        check(asked.Count == 3 && (string)asked[1]["words"] == "psst" && (string)asked[2]["do"] == "sign_in" && (bool)asked[2]["console"], "far: whispering and signing in are asked of the world");
    }

    public static async Task Run(Action<bool, string> check)
    {
        string root = Path.Combine(Path.GetTempPath(), "hw-crewtest-" + Environment.ProcessId), home = Path.Combine(root, "claude"), dir = Path.Combine(root, "crew");
        Directory.CreateDirectory(home);
        Environment.SetEnvironmentVariable("FAKE_CLAUDE_DIR", home);
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", null);
        void Act(string what) => File.WriteAllText(Path.Combine(home, "acts"), what);
        string[] Lines(string f) => File.Exists(Path.Combine(home, f)) ? File.ReadAllLines(Path.Combine(home, f)) : Array.Empty<string>();
        bool Alive(string run) { try { return !System.Diagnostics.Process.GetProcessById(int.Parse(run.Split(' ')[0])).HasExited; } catch (ArgumentException) { return false; } }

        // the book
        var b0 = CrewBook.Read((JsonObject)JsonNode.Parse("{\"cap\":7,\"context\":5,\"players\":[{\"name\":\" Te<a>sel \",\"on\":true},{\"name\":\"teasel\"},{\"name\":\"??\"},{\"name\":\"Jan Piet\",\"model\":\"opus\",\"language\":\"French\"}]}"));
        check(b0.Seats.Count == 2 && b0.Seats[0].Name == "Teasel" && b0.Cap == 1 && b0.Context == CrewBook.LeastContext, "a crew's file is read carefully");
        var b1 = CrewBook.Read(b0.ToJson());
        check(b1.ToJson().ToJsonString() == b0.ToJson().ToJsonString(), "and written as it was");
        check(CrewBook.CleanSay(5) == CrewBook.LeastSay && CrewBook.CleanSay(-3) == 0 && CrewBook.CleanSay(9999) == 500 && CrewBook.Read(new CrewBook { SayMax = 90 }.ToJson()).SayMax == 90, "how long a line may be is kept within reason");
        check(b1.SpokenBy(b1.Seats[0], null) == "" && b1.SpokenBy(b1.Seats[0], "English") == "English" && b1.SpokenBy(b1.Seats[1], "English") == "French"
              && new CrewBook { Language = "Dutch" } is var d && d.SpokenBy(b1.Seats[0], "English") == "Dutch" && d.SpokenBy(b1.Seats[1], "English") == "French", "they speak their own language, else what they all do, else the game's");
        Far(check);
        var knower = new CrewBook { Knows = { "Godric" }, Brief = "Meet {name} at dusk" };
        string sys = CrewText.SystemFor(new CrewSeat { Name = "Wren", Persona = "fond of {brief} and\nlists" }, knower, new CrewManner("Dutch", 80), "HOW {voice}");
        check(sys.Contains("Wren is fond of {brief} and lists") && sys.Contains("Meet {name} at dusk") && sys.EndsWith("HOW {voice}") && sys.Contains("Dutch") && sys.Contains("at most 80 characters") && sys.Contains("- Godric: with them you are Wren")
              && sys.Contains("Anybody else who steps out") && !sys.Contains("{candour}") && !sys.Contains("{persona}"), "what they are told is filled in, and what people typed is left as it is");
        check(CrewText.SystemFor(new CrewSeat { Name = "Wren" }, new CrewBook(), new CrewManner(""), "") is var plain && !plain.Contains("people here speak") && !plain.Contains("characters at a time") && !plain.Contains("{who}"), "nobody who knows: the honest answer to everybody");
        check(CrewText.Nudge(7).Contains("07:00") && CrewText.Nudge(23.5).Contains("23:30") && !CrewText.Nudge(null).Contains("{at}"), "the nudges go by the clock");

        // no Claude Code, signed out, signing in
        var none = new ClaudeCode(null, Path.Combine(root, "nowhere"));
        await none.Look();
        check(none.State == ClaudeState.Missing && none.Exe == null, "no Claude Code is said so");
        var claude = new ClaudeCode(null, Environment.ProcessPath);
        await claude.Look();
        check(claude.State == ClaudeState.SignedOut, $"signed out is seen ({claude.State}, {claude.Trouble})");
        Act("act:never");
        claude.SignIn();
        check(claude.State == ClaudeState.SigningIn, "signing in waits for the browser");
        claude.Cancel();
        check(await Until(() => claude.State == ClaudeState.SignedOut), "and can be given up");
        Act("");

        // the crew
        int opened = 0;
        var log = new System.Collections.Concurrent.ConcurrentQueue<string>();
        AgentGateway last = null;
        Crew Make(ClaudeCode cc, double grace = 0.5) => new(new CrewOptions
        {
            Dir = dir, Work = Path.Combine(root, "work"), Claude = cc, Log = log.Enqueue, Grace = TimeSpan.FromSeconds(grace), Server = true,
            Open = () =>
            {
                opened++;
                var g = last = new AgentGateway(new GatewayOptions { Port = Program.FreePort(), Token = "s3cret", JoinAddress = "127.0.0.1:7999", GameExe = Environment.ProcessPath, MaxAgents = 4, Spares = 0, Dir = Path.Combine(root, "bodies"), Log = log.Enqueue });
                return (g, "s3cret", g.Start());
            },
        });
        CrewStand Stand(Crew c, string n) => c.Stands().First(s => s.Seat.Name == n);
        Directory.CreateDirectory(dir);
        var crew = Make(claude);
        crew.Start();
        crew.Here(true);
        crew.Edit(b => { b.Pause = 0.3; b.Seats.Add(new CrewSeat { Name = "Teasel", Persona = "a builder", On = true }); b.Seats.Add(new CrewSeat { Name = "Yarrow", Persona = "an angler", Model = "opus" }); });
        await Task.Delay(900);
        check(opened == 0 && Lines("runs").Length == 0, "nobody signed in: nobody comes, and no body is started");
        claude.SignIn();
        check(await Until(() => claude.State == ClaudeState.SignedIn) && claude.Plan == "max" && !claude.PayPerUse, $"signed in, on a plan ({claude.State}, {claude.Plan})");
        check(await Until(() => crew.Playing.Contains("Teasel")), "then who is to play joins, with a body: " + string.Join(" | ", log.TakeLast(4)));
        check(Lines("runs").Length == 1 && Lines("runs")[0].Contains(" sonnet "), "one session, with the model asked for");
        check(await Until(() => File.ReadAllText(Path.Combine(dir, "Teasel.log")).Contains("→ join")), "what they do is in their log");
        check(!OperatingSystem.IsLinux() || File.GetUnixFileMode(Path.Combine(root, "work", "teasel.mcp.json")) == (UnixFileMode.UserRead | UnixFileMode.UserWrite), "the gateway's token is for this user's eyes only");
        check(await Until(() => Stand(crew, "Teasel").Steps > 3 && Stand(crew, "Teasel").Mood == CrewMood.Playing), "they go on by themselves");
        check(File.ReadAllLines(Path.Combine(dir, "tokens.jsonl")).Select(l => JsonNode.Parse(l)).Any(r => (string)r["name"] == "Teasel" && r["tools"] is JsonArray t && t.Any(x => (string)x == "look")), "the tokens are counted");

        crew.Whisper("Teasel", "Go and see the lake.");
        check(await Until(() => Lines("heard").Any(l => l.Contains("Go and see the lake."))) && await Until(() => File.ReadAllText(Path.Combine(dir, "Teasel.log")).Contains("✧ answers: To the voice")), "a whisper gets through, and is answered");
        check(await Until(() => Directory.GetFiles(Crew.VoiceBox(dir, "Teasel"), "*.txt").Length == 0), "and is heard once");

        // somebody speaks to them between two turns: no waiting for the pause to be over
        crew.Edit(b => b.Seat("Teasel").On = false);
        await Until(() => Stand(crew, "Teasel").Mood == CrewMood.Home);
        crew.Edit(b => { b.Pause = 60; b.Seat("Teasel").On = true; });
        check(await Until(() => File.ReadAllText(Path.Combine(dir, "Teasel.json")).Contains("pausing between turns")), "a pause between turns");
        File.WriteAllText(Path.Combine(home, "chat"), "");
        check(await Until(() => Lines("heard").Any(l => l.Contains("Someone is talking to you")), 2.5), "ends at once when somebody speaks to them");
        crew.Edit(b => { b.Pause = 0.3; b.Seat("Teasel").On = false; });
        await Until(() => Stand(crew, "Teasel").Mood == CrewMood.Home);
        File.Delete(Path.Combine(home, "heard"));
        File.Delete(Path.Combine(home, "runs"));
        crew.Edit(b => b.Seat("Teasel").On = true);
        check(await Until(() => crew.Playing.Contains("Teasel")), "and they are back");

        // another language, between turns or in the middle of one
        check(!File.ReadAllText(Path.Combine(home, "system.txt")).Contains("people here speak"), "nobody chose a language: nothing is said of it");
        crew.Edit(b => b.Language = "Dutch");
        check(await Until(() => Lines("heard").Count(l => l.Contains("people here in Dutch")) == 1), "another language reaches who plays");
        Act("act:busy");
        int steps = Stand(crew, "Teasel").Steps;
        await Until(() => Stand(crew, "Teasel").Steps > steps + 5);
        crew.Edit(b => b.Seat("Teasel").Language = "French");
        check(await Until(() => Lines("heard").Any(l => l.Contains("people here in French"))), "and one's own, in the middle of a turn");
        Act("");
        steps = Stand(crew, "Teasel").Steps;
        check(await Until(() => Stand(crew, "Teasel").Steps > steps + 4) && Lines("heard").Count(l => l.Contains("people here in")) == 2, "each is said once, and they go on");

        // how long a line may be: told, and kept to
        crew.Edit(b => b.SayMax = 60);
        check(await Until(() => Lines("heard").Count(l => l.Contains("at most 60 characters") && !l.Contains("people here in")) == 1), "a limit to what they say at a time reaches who plays");
        Act("act:talk");
        check(await Until(() => File.ReadAllText(Path.Combine(dir, "Teasel.log")).Contains("nobody heard that: it is 90 characters")), "a line past it is not said, and they are told so");
        crew.Edit(b => b.SayMax = 0);
        check(await Until(() => Lines("heard").Any(l => l.Contains("as much at once as you like"))), "and it can be taken away again");
        check(await Until(() => File.ReadAllText(Path.Combine(dir, "Teasel.log")).Contains("\"said\"")), "then the same line is said");
        Act("");

        // another joins, by an edit of the file (as tools/agents.py does)
        var file = JsonNode.Parse(File.ReadAllText(crew.File));
        file["players"][1]["on"] = true;
        File.WriteAllText(crew.File, file.ToJsonString());
        check(await Until(() => crew.Playing.Count == 2) && Lines("runs").Any(l => l.Contains(" opus ")), "an edit of the file is taken up");

        // one is sent home in the middle of a turn: a goodbye, then the session and the body are gone
        Act("act:busy");
        await Until(() => Stand(crew, "Yarrow").Steps > 12);
        string yarrow = Lines("runs").First(l => l.Contains(" opus "));
        crew.Edit(b => b.Seat("Yarrow").On = false);
        check(await Until(() => Stand(crew, "Yarrow").Mood == CrewMood.Home), "one is sent home");
        check(Lines("heard").Any(l => l.StartsWith(yarrow.Split(' ')[0]) && l.Contains("call leave")), "after a goodbye");
        check(!Alive(yarrow) && crew.Playing.Count == 1, "and is gone, session and body");
        Act("");

        // a long conversation is handed over to a fresh session, in the same body
        int runs = Lines("runs").Length;
        int bodies = log.Count(l => l.Contains("starting a body"));
        Act("act:long");
        check(await Until(() => Lines("runs").Length > runs), "a long conversation starts afresh");
        Act("");
        check(await Until(() => log.Any(l => l.Contains("taken over by a new session"))) && log.Count(l => l.Contains("starting a body")) == bodies, "in the same body");
        check(await Until(() => Lines("runs").Count(Alive) == 1), "and the old session quits");
        check(File.ReadAllText(Path.Combine(home, "system.txt")).Contains("people here speak French") && Lines("heard").Count(l => l.Contains("people here in French")) == 1, "the fresh one knows the language from the start");

        // nobody is there: they go home; somebody comes: they are back
        crew.Here(false);
        check(await Until(() => Stand(crew, "Teasel").Mood == CrewMood.Home) && !Lines("runs").Any(Alive), "nobody to play with: they go home");
        runs = Lines("runs").Length;
        await Task.Delay(800);
        check(Lines("runs").Length == runs, "and stay there");
        crew.Here(true);
        check(await Until(() => crew.Playing.Contains("Teasel")), "somebody is back: so are they");
        check(Lines("heard").Last(l => l.Contains("join as Teasel")).Contains("You are back in the valley"), "and they know it");

        // the plan is used past the cap
        Act("act:used");
        check(await Until(() => Stand(crew, "Teasel") is { Mood: CrewMood.Resting, Why: "plan", Until: not null }), "past the cap they rest till the window opens");
        check(await Until(() => !Lines("runs").Any(Alive)) && crew.Playing.Count == 0, "and nothing runs meanwhile");
        Act("");
        crew.Edit(b => b.Seat("Teasel").On = false);
        check(await Until(() => Stand(crew, "Teasel").Mood == CrewMood.Home), "who rests can be sent home");

        // the game is open in two places
        var second = Make(claude);
        second.Start();
        check(second.Elsewhere, "a second game does not take the crew of the first");
        second.Stop();

        // the game closes: all of it stops at once
        crew.Edit(b => b.Seat("Teasel").On = true);
        check(await Until(() => crew.Playing.Contains("Teasel")), "and comes back");
        var t0 = DateTime.UtcNow;
        crew.Stop();
        check((DateTime.UtcNow - t0).TotalSeconds < 4 && !Lines("runs").Any(Alive) && last.Players.Count == 0, $"the game closes: everybody stops at once ({(DateTime.UtcNow - t0).TotalSeconds:0.0} s)");

        // paid by use: a budget
        File.Delete(Path.Combine(home, "signed_in"));
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "k");
        var paid = new ClaudeCode(null, Environment.ProcessPath);
        await paid.Look();
        check(paid.PayPerUse, "a key and no plan: paid by use");
        crew = Make(paid);
        crew.Start();
        crew.Here(true);
        crew.Edit(b => b.Budget = 1);
        check(await Until(() => Stand(crew, "Teasel") is { Mood: CrewMood.Resting, Why: "budget" }), "past the budget they rest");
        check(crew.Spent is >= 1 and < 2.5 && Lines("runs").Last().EndsWith("key=k"), $"what they cost is added up ({crew.Spent})");
        crew.Edit(b => b.Budget = 20);
        check(await Until(() => crew.Playing.Contains("Teasel")), "a higher budget, and they are back");
        crew.Stop();
        File.WriteAllText(Path.Combine(home, "signed_in"), "");
        await paid.Look();
        check(paid.Plan == "max", "a plan goes before a key in the environment");

        // a session that cannot start is tried again, not at once
        Act("act:broken");
        crew = Make(paid);
        crew.Start();
        crew.Here(true);
        check(await Until(() => Stand(crew, "Teasel") is { Mood: CrewMood.Trouble, Until: not null }) && Stand(crew, "Teasel").Why.Contains("no such model"), $"what is wrong is said ({Stand(crew, "Teasel").Why})");
        check(Lines("runs").Last().EndsWith("key="), "on the plan no key goes along");
        crew.Stop();
        Act("");
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", null);

        // a game that plays itself: they come only when asked, unless Auto
        crew = new Crew(new CrewOptions { Dir = dir, Work = Path.Combine(root, "work"), Claude = none, Log = log.Enqueue, Open = () => (null, null, "no") });
        crew.Start();
        check(!crew.Book.Seats.Any(s => s.On), "in one's own game they stay home till they are asked");
        crew.Edit(b => { b.Auto = true; b.Seat("Yarrow").On = true; });
        crew.Stop();
        crew = new Crew(new CrewOptions { Dir = dir, Work = Path.Combine(root, "work"), Claude = none, Log = log.Enqueue, Open = () => (null, null, "no") });
        crew.Start();
        check(crew.Book.Seat("Yarrow").On, "unless they are to come by themselves");
        crew.Stop();
        try { Directory.Delete(root, true); } catch (IOException) { }
    }
}
