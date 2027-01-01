// One AI player (engine-free): a Claude Code session held open on its stdin, told to carry on after every turn, until it is time to go.
//
// The session's only tools are the game's (the agent gateway's: it joins with a name and gets a body); it has no shell and no files,
// and runs in a folder of its own. Its MCP session, and with it the body, lasts as long as the process. When Claude ends its turn the
// runner waits a moment (CrewBook.Pause) and tells it to go on, or at once when somebody speaks to it. A conversation longer than
// CrewBook.Context starts afresh: the player writes down what matters (its notebook) and a new session takes the body over where it
// stands. When the plan's windows are used past the cap, or the money is up, it says goodbye and comes back later.
//
// In the crew's folder it keeps: <name>.log (all that happens), <name>.json (how it stands, for the page and tools/agents.py), lines in
// tokens.jsonl (tools/agents.py tokens adds them up), voice/<name>/*.txt (what the voice says that only it hears: a file a saying, gone once heard).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Agents.Crew
{
    public enum CrewMood
    {
        /// <summary>Not playing.</summary>
        Home,
        /// <summary>On the way: Claude and the body start.</summary>
        Coming,
        Playing,
        /// <summary>Saying goodbye.</summary>
        Going,
        /// <summary>A break until Until: the plan's window is used up to the cap, or the money is.</summary>
        Resting,
        /// <summary>Claude stopped or cannot be had; it is tried again at Until.</summary>
        Trouble,
    }

    sealed class CrewMember
    {
        static readonly Regex clockSeen = new("\"clock\":\\s*\"(\\d\\d?):(\\d\\d)\"|\"hour\":\\s*([\\d.]+),\\s*\"day\"", RegexOptions.Compiled);
        static readonly Regex toVoice = new("^[\\s*_]*To the voice\\s*[:,]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        static readonly object tokensFile = new();

        readonly Crew crew;
        readonly CrewSeat seat;
        readonly CrewBook book;
        readonly string statusPath, logPath;
        readonly bool been;
        readonly object pipe = new();      // (claude's stdin, and what was said through it and not heard yet)
        readonly object logLock = new();
        Thread thread;

        volatile bool stopping;            // at once
        volatile string leaveWhy;          // after a goodbye
        Process proc, before;              // (before: the session this one takes over from, till it has the body)
        bool hearing;                      // a turn is running: what is sent now is taken in at its next step
        bool leaving;                      // saying goodbye: the voice waits
        (string Text, bool Heard) bye;     // the goodbye asked for, and whether it was taken in
        CrewManner manner, told;           // how they are to speak with people, and what this session was told of it
        (string Text, bool Heard) turnTo;  // another manner, said in the middle of a turn, and whether it was taken in
        bool gotAnswer;                    // this session has said something
        (bool On, bool Heard, int At) doze;
        readonly HashSet<string> joins = new();
        readonly Dictionary<string, string> spoken = new();
        readonly Dictionary<string, (double Used, double? Resets, string Status)> limits = new();
        (double Hour, DateTime When)? clock;
        JsonObject call;
        double costSoFar;
        string lastError;

        // how it stands (read by the page from another thread: each is set whole)
        public string Name => seat.Name;
        public string Model => seat.Model;
        public CrewMood Mood { get; private set; } = CrewMood.Coming;
        public DateTime? Until { get; private set; }
        /// <summary>Why it rests or what is wrong: "plan", "budget", or what Claude Code said.</summary>
        public string Why { get; private set; }
        public string Said { get; private set; }
        public int Turns { get; private set; }
        public int Steps { get; private set; }
        public int Context { get; private set; }
        public double Cost { get; private set; }
        public long TokensNew, TokensRead, TokensWrite, TokensOut;
        public bool Done { get; private set; }
        public bool Leaving => leaveWhy != null || stopping;
        readonly double started = Now();
        double lastEvent;
        string session = "", state = "starting";

        public CrewMember(Crew crew, CrewSeat seat, CrewBook book, CrewManner manner)
        {
            this.crew = crew; this.seat = seat.Clone(); this.book = book.Clone(); this.manner = manner;
            statusPath = Path.Combine(crew.Dir, seat.Name + ".json");
            logPath = Path.Combine(crew.Dir, seat.Name + ".log");
            been = File.Exists(statusPath);
        }

        static double Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        static DateTime At(double unix) => DateTimeOffset.FromUnixTimeMilliseconds((long)(unix * 1000)).LocalDateTime;

        // ---------------------------------------------------------------- from outside

        public void Start()
        {
            try { if (new FileInfo(logPath) is { Exists: true, Length: > 20_000_000 }) File.Move(logPath, logPath + ".old", true); } catch (IOException) { }
            Say($"===== {Name} starts ({seat.Model}) =====");
            thread = new Thread(Run) { IsBackground = true, Name = "crew " + Name };
            thread.Start();
        }

        /// <summary>Asks them to say goodbye and go home (they have a minute and a half for it).</summary>
        public void Leave(string why)
        {
            if (leaveWhy != null) return;
            leaveWhy = why;
            lock (pipe)
            {
                // (in the middle of a turn they hear it at their next step; otherwise the runner's own thread says it)
                if (hearing && !leaving && !doze.On) AskGoodbye(why);
            }
            if (Mood != CrewMood.Home) Save("saying goodbye", CrewMood.Going);
            var t = new Timer(_ => { if (!Done) { Say("the goodbye took too long"); StopNow(); } }, null, 90_000, Timeout.Infinite);
            _ = Task.Run(async () => { while (!Done) await Task.Delay(1000); t.Dispose(); });
        }

        static string Goodbye(string why) =>
            $"{why}: write in your notebook what you want to know when you are back (remember; your plan above all), say a short goodbye if anyone is near, then call leave. Nothing else now.";

        bool AskGoodbye(string why)
        {
            lock (pipe)
            {
                leaving = true;
                bye = (Goodbye(why), false);
                return Send(bye.Text);
            }
        }

        /// <summary>Stops at once.</summary>
        public void StopNow()
        {
            stopping = true;
            Kill(proc);
            Kill(before);
        }

        public bool Wait(int ms) => thread?.Join(ms) ?? true;

        static void Kill(Process p)
        {
            try { if (p is { HasExited: false }) p.Kill(true); } catch (Exception) { }
        }

        /// <summary>Called by the crew twice a second: lets the voice through while a turn runs, and another manner of speaking.</summary>
        public void Listen()
        {
            lock (pipe)
            {
                if (!hearing || leaving || leaveWhy != null) return;
                Speak();
                // (falling asleep: the fresh conversation begins with it)
                if (!doze.On && Switch() is { } say && Send(say)) turnTo = (say, false);
            }
        }

        /// <summary>How they are to speak with people from now on (as the crew says twice a second).</summary>
        public void Speaks(CrewManner how) { lock (pipe) manner = how; }

        /// <summary>What to tell the running conversation if another language or length was chosen since it was told, or null. Told only once.</summary>
        string Switch()
        {
            lock (pipe)
            {
                if (manner == told) return null;
                string say = CrewText.SpeakNow(told, manner);
                told = manner;
                return say;
            }
        }

        // ---------------------------------------------------------------- the log and the files

        void Say(string line)
        {
            lock (logLock)
                try { File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss} {line}\n"); } catch (IOException) { }
        }

        void Save(string newState = null, CrewMood? mood = null, DateTime? until = null, string why = null)
        {
            if (newState != null) state = newState;
            if (mood is { } m) (Mood, Until, Why) = (m, until, why);
            var st = new JsonObject
            {
                ["name"] = Name, ["model"] = seat.Model, ["started"] = started, ["turns"] = Turns, ["steps"] = Steps, ["context"] = Context, ["state"] = state,
                ["usage"] = Windows(), ["pid"] = Environment.ProcessId, ["claude"] = Pid(proc),
                ["tokens"] = new JsonObject { ["in"] = TokensNew, ["read"] = TokensRead, ["write"] = TokensWrite, ["out"] = TokensOut }, ["cost"] = Math.Round(Cost, 4),
                ["session"] = session, ["said"] = Said, ["last_event"] = lastEvent, ["updated"] = Now(),
            };
            try { CrewBook.WriteWhole(statusPath, st.ToJsonString(CrewBook.Pretty)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }

        static int? Pid(Process p) { try { return p is { HasExited: false } ? p.Id : null; } catch (Exception) { return null; } }

        JsonObject Windows()
        {
            var o = new JsonObject();
            lock (limits) foreach (var (w, v) in limits) o[w] = v.Used;
            return o;
        }

        void Count(JsonObject row)
        {
            var line = new JsonObject { ["t"] = Math.Round(Now(), 1), ["name"] = Name, ["model"] = seat.Model };
            foreach (var (k, v) in row.ToList()) line[k] = v?.DeepClone();
            lock (tokensFile)
                try { File.AppendAllText(Path.Combine(crew.Dir, "tokens.jsonl"), line.ToJsonString(CrewBook.Plain) + "\n"); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // (never a reason to stop playing)
        }

        // ---------------------------------------------------------------- the voice

        string Box => Crew.VoiceBox(crew.Dir, Name);
        List<string> Unheard() => Directory.Exists(Box) ? Directory.GetFiles(Box, "*.txt").OrderBy(f => f, StringComparer.Ordinal).ToList() : new();

        static string ReadAll(string file) { try { return File.ReadAllText(file).Trim(); } catch (IOException) { return ""; } }

        /// <summary>Says what waits in the box into the running conversation. Whether there was anything.</summary>
        bool Speak()
        {
            lock (pipe)
            {
                var files = Unheard().Where(f => !spoken.ContainsKey(f)).ToList();
                string words = string.Join("\n", files.Select(ReadAll).Where(t => t.Length > 0));
                if (words.Length == 0) return false;
                string text = $"A voice speaks to you, and nobody else hears it:\n\n{words}\n\n(Before anything else, answer it: a line of plain text that begins with \"To the voice:\".)";
                if (!Send(text)) return false;   // (it stays in the box, for the next session)
                foreach (var f in files) spoken[f] = text;
                return true;
            }
        }

        /// <summary>Claude took a message in: if it was the voice's, it is out of the box, and remembered for a fresh conversation.</summary>
        void Heard(JsonNode content)
        {
            string said = content is JsonArray arr ? string.Join("\n", arr.Where(b => (string)b?["type"] == "text").Select(b => (string)b["text"])) : content is JsonValue v && v.TryGetValue(out string s) ? s : "";
            List<string> words;
            lock (pipe)
            {
                if (doze.On && said.Contains(CrewText.Doze)) doze.Heard = true;
                if (bye.Text != null && said.Contains(bye.Text)) bye.Heard = true;
                if (turnTo.Text != null && said.Contains(turnTo.Text)) turnTo.Heard = true;
                var files = spoken.Where(kv => said.Contains(kv.Value)).Select(kv => kv.Key).ToList();
                if (files.Count == 0) return;
                words = files.Select(ReadAll).ToList();
                foreach (var f in files) { spoken.Remove(f); try { File.Delete(f); } catch (IOException) { } }
                var all = Remembered().Concat(words.Select(w => (Now(), w))).TakeLast(3);
                try { CrewBook.WriteWhole(Path.Combine(Box, "heard.json"), new JsonArray(all.Select(x => (JsonNode)new JsonArray(x.Item1, x.Item2)).ToArray()).ToJsonString(CrewBook.Plain)); }
                catch (IOException) { }
            }
            Say("✧ heard the voice: " + string.Join(" / ", words));
        }

        /// <summary>The last things the voice said, of the past two hours.</summary>
        List<(double When, string Words)> Remembered()
        {
            try
            {
                return ((JsonArray)JsonNode.Parse(File.ReadAllText(Path.Combine(Box, "heard.json")))).Select(x => ((double)x[0], (string)x[1])).Where(x => Now() - x.Item1 < 7200).ToList();
            }
            catch (Exception) { return new(); }
        }

        string Reminder()
        {
            var said = Remembered();
            return said.Count == 0 ? "" : " One thing is still clear to you, what the voice that only you hear said to you before, the latest last: "
                + string.Join(" ", said.Select(x => $"“{x.Words}”")) + " If it is not done yet, it still stands.";
        }

        // ---------------------------------------------------------------- the process

        void Spawn()
        {
            // (what is long or secret goes in files only this user reads: a command line is there for anybody to see, and Windows' is short)
            Directory.CreateDirectory(crew.Work);
            string own = CrewBook.FileName(Name), system = Path.Combine(crew.Work, own + ".system.txt"), mcp = Path.Combine(crew.Work, own + ".mcp.json");
            CrewManner speak;
            lock (pipe) speak = told = manner;
            WriteOwn(system, CrewText.SystemFor(seat, book, speak, AgentGateway.Instructions));
            var server = new JsonObject { ["type"] = "http", ["url"] = crew.GatewayUrl };
            if (crew.GatewayToken is { Length: > 0 } token) server["headers"] = new JsonObject { ["Authorization"] = "Bearer " + token };
            WriteOwn(mcp, new JsonObject { ["mcpServers"] = new JsonObject { ["hearthwick"] = server } }.ToJsonString());
            var psi = crew.Claude.Command("-p", "--model", seat.Model,
                "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--replay-user-messages",
                "--mcp-config", mcp, "--strict-mcp-config", "--tools", "", "--allowedTools", "mcp__hearthwick", "--permission-mode", "dontAsk",
                "--setting-sources", "local", "--no-session-persistence", "--system-prompt-file", system);
            psi.Environment["MCP_TOOL_TIMEOUT"] = "300000";   // (a join can wait for a body to build its world)
            psi.WorkingDirectory = crew.Work;
            psi.UseShellExecute = false;
            psi.RedirectStandardInput = psi.RedirectStandardOutput = psi.RedirectStandardError = true;
            psi.StandardInputEncoding = psi.StandardOutputEncoding = psi.StandardErrorEncoding = new UTF8Encoding(false);
            var p = Process.Start(psi) ?? throw new InvalidOperationException("Claude Code did not start");
            p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) { lastError = e.Data.Trim(); Say("! " + e.Data); } };
            p.BeginErrorReadLine();
            lock (pipe)
            {
                proc = p;
                Context = 0; doze = default; bye = default; turnTo = default; joins.Clear(); costSoFar = 0; gotAnswer = false; lastError = null;
            }
            if (stopping) Kill(p);   // (stopped just as it started)
            Say($"claude started (pid {p.Id}, {seat.Model})");
        }

        static void WriteOwn(string path, string text)
        {
            if (File.Exists(path)) File.Delete(path);
            var opt = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) opt.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using var w = new StreamWriter(path, new UTF8Encoding(false), opt);
            w.Write(text);
        }

        bool Send(string text)
        {
            Say("» " + text);
            string line = new JsonObject { ["type"] = "user", ["message"] = new JsonObject { ["role"] = "user", ["content"] = text } }.ToJsonString();
            lock (pipe)
            {
                try
                {
                    proc.StandardInput.Write(line + "\n");
                    proc.StandardInput.Flush();
                    return hearing = true;
                }
                catch (Exception e) when (e is IOException or InvalidOperationException or NullReferenceException) { return false; }
            }
        }

        /// <summary>Closes a session's stdin (it finishes and quits), then makes sure it is gone.</summary>
        static void End(Process p, int seconds)
        {
            if (p == null) return;
            try { p.StandardInput.Close(); } catch (Exception) { }
            try { if (!p.WaitForExit(seconds * 1000)) Kill(p); } catch (Exception) { }
            p.Dispose();
        }

        /// <summary>The session before this one may quit: this one has its body.</summary>
        void LetGo()
        {
            var old = Interlocked.Exchange(ref before, null);
            if (old != null) _ = Task.Run(() => End(old, 10));
        }

        // ---------------------------------------------------------------- a turn

        /// <summary>An answer comes a block at a time, each with the usage of the whole: one line in the tokens' log for all of them.</summary>
        void StepBegins(JsonObject m)
        {
            if (call != null && (string)call["call"] == (string)m["id"]) return;
            StepEnds();
            var u = m["usage"];
            var row = new JsonObject
            {
                ["call"] = (string)m["id"], ["conv"] = session.Length > 8 ? session[..8] : session, ["in"] = Long(u, "input_tokens"), ["read"] = Long(u, "cache_read_input_tokens"),
                ["write"] = Long(u, "cache_creation_input_tokens"), ["tools"] = new JsonArray(),
            };
            // (none in what Claude Code says itself, an error for one)
            if ((long)row["in"] + (long)row["read"] + (long)row["write"] > 0) call = row;
        }

        static long Long(JsonNode o, string k) => o?[k] is JsonValue v && v.TryGetValue(out long n) ? n : 0;
        static double Double(JsonNode o, string k) => o?[k] is JsonValue v && v.TryGetValue(out double n) ? n : 0;

        void StepEnds()
        {
            var row = call;
            call = null;
            if (row == null) return;
            TokensNew += (long)row["in"]; TokensRead += (long)row["read"]; TokensWrite += (long)row["write"];
            Count(row);
        }

        void TurnEnds(JsonObject e)
        {
            StepEnds();
            double cost = Double(e, "total_cost_usd");
            long wrote = Long(e["usage"], "output_tokens");
            TokensOut += wrote;
            double add = Math.Max(0, cost - costSoFar);
            Cost += add;
            crew.Spend(add);
            costSoFar = Math.Max(costSoFar, cost);
            Count(new JsonObject { ["turn"] = Turns, ["out"] = wrote, ["think"] = Long(e["usage"]?["output_tokens_details"], "thinking_tokens"), ["cost"] = Math.Round(add, 5), ["windows"] = Windows() });
        }

        /// <summary>Follows the running turn to its end: its result, or null if Claude went away.</summary>
        JsonObject Turn()
        {
            JsonObject result = null;
            try { result = Follow(); }
            catch (Exception e) { Say("? " + e.Message); }
            StepEnds();   // (cut off in the middle of a turn)
            lock (pipe)
            {
                hearing = false;
                if (result == null) spoken.Clear();   // (still in the box: said again to the next session)
            }
            LetGo();
            return result;
        }

        /// <summary>Past the conversation's length the player is told, in the middle of what it does, to write down what matters and stop;
        /// Play() then goes on with a fresh session. Said again if it carries on all the same.</summary>
        void Doze()
        {
            lock (pipe)
            {
                if (Context <= book.Context || leaving || !hearing || doze.On && Context < doze.At + 20000) return;
                Say($"the conversation is {Context / 1000}k tokens long: time to write things down");
                if (Send(CrewText.Doze)) doze = (true, false, Context);
            }
        }

        static string Cut(string s, int n) => s.Length <= n ? s : s[..n];
        static string Flat(string s) => string.Join(" ", s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        JsonObject Follow()
        {
            var p = proc;
            while (p.StandardOutput.ReadLine() is { } line)
            {
                JsonObject e;
                try { e = JsonNode.Parse(line) as JsonObject; } catch (System.Text.Json.JsonException) { e = null; }
                if (e == null) { Say("? " + Cut(line.TrimEnd(), 200)); continue; }
                lastEvent = Now();
                switch ((string)e["type"])
                {
                    case "system" when (string)e["subtype"] == "init" && (string)e["session_id"] != session:
                        session = (string)e["session_id"] ?? "";
                        Say($"session {Cut(session, 8)}: {e["model"]}, MCP {string.Join(", ", (e["mcp_servers"] as JsonArray ?? new()).Select(m => $"{m["name"]} {m["status"]}"))}, {(e["tools"] as JsonArray)?.Count ?? 0} tools");
                        break;
                    case "assistant":
                        if (e["message"] is JsonObject msg) Answered(msg);
                        Save();
                        Doze();
                        break;
                    case "user":
                        if ((bool?)e["isReplay"] == true) Heard(e["message"]?["content"]);
                        else Results(e["message"]?["content"] as JsonArray);
                        break;
                    case "rate_limit_event":
                        Limits(e["rate_limit_info"] as JsonObject);
                        break;
                    case "result":
                        Turns++;
                        TurnEnds(e);
                        bool bad = (bool?)e["is_error"] == true;
                        if (bad) lastError = Flat(e["result"]?.ToString() ?? "");
                        Say($"— turn {Turns} done in {Double(e, "duration_ms") / 1000:0}s ({Long(e, "num_turns")} steps, context {Context / 1000}k){(bad ? " ERROR " + Cut(lastError, 200) : "")}");
                        Save();
                        lock (pipe)
                        {
                            // (the voice spoke, the doze, another manner or the goodbye came just as the turn ended: it has a turn of its own, which comes now)
                            if (!bad && (spoken.Count > 0 || doze.On && !doze.Heard || bye.Text != null && !bye.Heard || turnTo.Text != null && !turnTo.Heard)) continue;
                            hearing = false;
                        }
                        return e;
                }
            }
            return null;
        }

        void Answered(JsonObject m)
        {
            StepBegins(m);
            var u = m["usage"];
            long ctx = Long(u, "input_tokens") + Long(u, "cache_read_input_tokens") + Long(u, "cache_creation_input_tokens");
            if (ctx > 0) { Context = (int)ctx; gotAnswer = true; }
            foreach (var b in m["content"] as JsonArray ?? new())
                switch ((string)b?["type"])
                {
                    case "text" when !string.IsNullOrWhiteSpace((string)b["text"]):
                        string said = ((string)b["text"]).Trim().Replace("\n", " ");
                        if (ctx > 0) Said = said;
                        Say(toVoice.IsMatch(said) ? "✧ answers: " + Cut(said, 1500) : $"{Name}: {Cut(said, 400)}");
                        break;
                    case "tool_use":
                        Steps++;
                        string tool = ((string)b["name"] ?? "").Replace("mcp__hearthwick__", "");
                        (call?["tools"] as JsonArray)?.Add(tool);
                        if (tool == "join") joins.Add((string)b["id"]);
                        if (!leaving && leaveWhy == null && Mood != CrewMood.Playing && tool != "join") Save("playing", CrewMood.Playing);
                        Say($"→ {tool} {Cut((b["input"] ?? new JsonObject()).ToJsonString(CrewBook.Plain), 200)}");
                        break;
                }
        }

        void Results(JsonArray content)
        {
            foreach (var b in content ?? new())
            {
                if ((string)b?["type"] != "tool_result") continue;
                bool bad = (bool?)b["is_error"] == true;
                if (!bad && joins.Contains((string)b["tool_use_id"] ?? ""))
                {
                    LetGo();
                    if (!leaving && leaveWhy == null) Save("playing", CrewMood.Playing);
                }
                var texts = b["content"] switch
                {
                    JsonArray arr => arr.Where(x => (string)x?["type"] == "text").Select(x => (string)x["text"] ?? "").ToList(),
                    JsonValue v when v.TryGetValue(out string s) => new List<string> { s },
                    _ => new List<string>(),
                };
                if (clockSeen.Matches(string.Join(" ", texts)).LastOrDefault() is { } c)
                    clock = (c.Groups[3].Success ? double.Parse(c.Groups[3].Value, CultureInfo.InvariantCulture) : int.Parse(c.Groups[1].Value) + int.Parse(c.Groups[2].Value) / 60.0, DateTime.UtcNow);
                var chat = texts.Where(x => x.StartsWith("Chat since your last step:")).ToList();
                string text = string.Join(" ", texts.Except(chat));
                Say($"  {(bad ? "!" : "←")} {Cut(Flat(text), 240)}");
                var lines = chat.SelectMany(x => x.Split('\n').Skip(1)).ToList();
                if (lines.Count == 0 && text.StartsWith('{'))   // (a structured answer carries it as "chat")
                    try { lines = (JsonNode.Parse(text)?["chat"] as JsonArray ?? new()).Select(x => x?.ToString()).ToList(); } catch (System.Text.Json.JsonException) { }
                foreach (var l in lines) Say("  💬 " + Cut(l ?? "", 300));
            }
        }

        void Limits(JsonObject info)
        {
            if (info == null) return;
            lock (limits)
            {
                foreach (var (w, v) in info["unifiedWindows"] as JsonObject ?? new())
                    limits[w] = (Double(v, "utilization"), v?["resetsAt"] is JsonValue r && r.TryGetValue(out double at) ? at : null, (string)v?["status"] ?? "allowed");
                if ((string)info["status"] is { } st && st != "allowed" && (string)info["rateLimitType"] is { } type)
                    limits[type] = (limits.TryGetValue(type, out var had) ? had.Used : 1, info["resetsAt"] is JsonValue r2 && r2.TryGetValue(out double at2) ? at2 : null, st);
            }
        }

        /// <summary>The plan's window that is used past the cap (or shut), the one that opens last; null: none.</summary>
        (string Window, double Used, double Resets)? OverCap()
        {
            (string, double, double)? worst = null;
            lock (limits)
                foreach (var (w, v) in limits)
                    // ("allowed_warning" is only the plan's early word that a window fills up: the cap decides about that)
                    if ((!v.Status.StartsWith("allowed") || v.Used >= book.Cap) && v.Resets is { } at && (worst == null || at > worst.Value.Item3)) worst = (w, v.Used, at);
            return worst;
        }

        /// <summary>The fullest window of the plan, 0..1 (null: not heard of any).</summary>
        public double? Used { get { lock (limits) return limits.Count == 0 ? null : limits.Values.Max(v => v.Used); } }

        // ---------------------------------------------------------------- playing

        double? Hour => clock is { } c ? (c.Hour + (DateTime.UtcNow - c.When).TotalMinutes) % 24 : null;
        bool PastEnd => seat.Until is { } u && Now() >= u;
        bool Over => stopping || leaveWhy != null;

        void Nap(double seconds)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (!Over && DateTime.UtcNow < end) Thread.Sleep((int)Math.Clamp((end - DateTime.UtcNow).TotalMilliseconds, 1, 250));
        }

        enum Ended { Stop, Gone, Cap, Budget }

        void Run()
        {
            try { Live(); }
            catch (Exception e) { Say("? " + e); }
            End(proc, stopping ? 0 : 5);
            End(before, stopping ? 0 : 5);
            crew.SendHome(Name);
            Save("stopped", CrewMood.Home);
            Say("===== stopped =====");
            Done = true;
        }

        void Live()
        {
            string again = CrewText.Back.Replace("{name}", Name);
            string prompt = been ? again : CrewText.Begin.Replace("{name}", Name);
            if (!string.IsNullOrWhiteSpace(seat.Told)) prompt += " But first of all, for it has only just happened to you: " + seat.Told.Trim();
            int backoff = 30;
            while (!Over && !PastEnd)
            {
                Save("starting", CrewMood.Coming);
                leaving = false;
                string wrong = crew.Ready(() => Over);
                var why = Ended.Gone;
                int turns = Turns;
                if (wrong == null && !Over)
                {
                    try { Spawn(); why = Send(prompt + Reminder()) ? Play() : Ended.Gone; }
                    catch (Exception e) when (e is IOException or InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException) { wrong = e.Message; Say("? " + e.Message); }
                    End(proc, stopping ? 0 : 20);
                    proc = null;
                    LetGo();
                }
                if (Over || why == Ended.Stop) return;
                if (Turns > turns && gotAnswer) { backoff = 30; prompt = again; }
                if (why is Ended.Cap or Ended.Budget)
                {
                    crew.SendHome(Name);
                    var until = why == Ended.Cap && OverCap() is { } c ? At(Math.Max(Now() + 60, c.Resets + 60)) : (DateTime?)null;
                    Save(until is { } u ? $"resting until {u.ToString("ddd HH:mm", CultureInfo.InvariantCulture)}" : "resting: the budget is spent", CrewMood.Resting, until, why == Ended.Cap ? "plan" : "budget");
                    if (until is { } at) Nap((at - DateTime.Now).TotalSeconds);
                    else while (!Over && crew.Broke(book)) Nap(5);
                    lock (limits) limits.Clear();
                    continue;
                }
                if (!gotAnswer) _ = crew.Claude.Look();   // (signed out meanwhile, perhaps)
                string trouble = wrong ?? lastError ?? "Claude Code stopped";
                Say($"claude went away; starting again in {backoff}s");
                Save($"restarting in {backoff}s", CrewMood.Trouble, DateTime.Now.AddSeconds(backoff), trouble);
                Nap(backoff);
                backoff = Math.Min(backoff * 2, 900);
            }
        }

        /// <summary>Turn after turn in the running session, till it ends. Why it did.</summary>
        Ended Play()
        {
            int backoff = 30;
            while (true)
            {
                var result = Turn();
                if (result == null || stopping) return stopping ? Ended.Stop : Ended.Gone;
                if (leaveWhy is { } bye)
                {
                    if (!leaving) Farewell(bye);
                    return Ended.Stop;
                }
                var cap = OverCap();
                string called = null;
                if ((bool?)result["is_error"] == true)
                {
                    if (cap != null) return Ended.Cap;
                    if (!gotAnswer) return Ended.Gone;   // (not one answer: not signed in, no such model... a fresh start, later)
                    Say($"an error; trying again in {backoff}s");
                    Save($"backing off {backoff}s", CrewMood.Trouble, DateTime.Now.AddSeconds(backoff), lastError);
                    Nap(backoff);
                    backoff = Math.Min(backoff * 2, 900);
                }
                else
                {
                    backoff = 30;
                    if (PastEnd) { Farewell("Evening has come for you: it is time to go home"); return Ended.Stop; }
                    if (cap is { } c)
                    {
                        Say($"the plan's {c.Window.Replace('_', '-')} window is at {c.Used * 100:0}% (cap {book.Cap * 100:0}%): a break until {At(c.Resets):ddd HH:mm}");
                        Farewell("You are tired and need a rest for a while");
                        return Ended.Cap;
                    }
                    if (crew.Broke(book))
                    {
                        Say($"the crew has cost ${crew.Spent:0.00} (budget ${book.Budget:0.00}): a break");
                        Farewell("You are tired and need a rest for a while");
                        return Ended.Budget;
                    }
                    if (doze.On || Context > book.Context)
                    {
                        if (!HandOver()) return Ended.Gone;
                        continue;
                    }
                    Save("pausing between turns", CrewMood.Playing);
                    called = Pause();
                }
                if (stopping) return Ended.Stop;
                if (leaveWhy is { } late) { Farewell(late); return Ended.Stop; }
                Save("playing", CrewMood.Playing);
                if (called == "voice" && Speak()) continue;
                if (!Send((called == "chat" ? CrewText.ChatNudge : CrewText.Nudge(Hour)) + (Switch() is { } say ? "\n\n" + say : ""))) return Ended.Gone;
            }
        }

        /// <summary>The pause between two turns; it ends early when the voice speaks ("voice") or somebody waits for an answer ("chat").</summary>
        string Pause()
        {
            var end = DateTime.UtcNow.AddSeconds(book.Pause);
            while (!Over && DateTime.UtcNow < end)
            {
                if (Unheard().Count > 0) return "voice";
                if (crew.ChatWaiting(Name) > 0) { Say($"someone is talking to {Name} (or trading): carrying on now"); return "chat"; }
                Nap(Math.Min(3, (end - DateTime.UtcNow).TotalSeconds));
            }
            return null;
        }

        void Farewell(string why)
        {
            Save("saying goodbye", CrewMood.Going);
            if (AskGoodbye(why)) Turn();
        }

        /// <summary>The conversation got long: a fresh session joins as the same name, which takes the body over where it stands, and only
        /// then the old one quits (its session no longer holds the body, so the player stays in the world: LetGo). Whether it was sent on
        /// its way; its first turn is Play()'s, as any other.</summary>
        bool HandOver()
        {
            Say($"the conversation is {Context / 1000}k tokens long: a fresh one takes over");
            before = proc;
            Spawn();
            return Send(CrewText.Wake.Replace("{name}", Name) + Reminder());
        }
    }
}
