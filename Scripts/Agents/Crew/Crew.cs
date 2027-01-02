// The AI players of a game (engine-free; docs/agents.md): whoever hosts the game has them (a player's own game, CrewFeature.cs, or a
// dedicated server), and they stop with it. Who they are is in crew.json (CrewBook); each that is to play has a runner (CrewMember) holding a
// Claude Code session, and a body: a headless copy of the game that the crew's own agent gateway starts.
//
// They cost tokens (and memory: over a gigabyte a body), so they only play while there is somebody to play with: the game says so
// (Here). When nobody is, they say goodbye after Grace, write down what they were at and go home, and come back when somebody does.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Agents.Crew
{
    public sealed class CrewOptions
    {
        /// <summary>The crew's folder: crew.json, the logs, how each stands, the voice.</summary>
        public string Dir;
        /// <summary>Where the Claude Code sessions run: outside any project, or they would read its notes.</summary>
        public string Work;
        /// <summary>The gateway that gives them bodies in this game, started (or why not).</summary>
        public Func<(AgentGateway Gateway, string Token, string Error)> Open;
        public Action<string> Log;
        /// <summary>Nobody is there any more: how long they wait before they go home.</summary>
        public TimeSpan Grace = TimeSpan.FromMinutes(3);
        public ClaudeCode Claude;
        /// <summary>The language of the game itself, in English words: what they speak where nobody chose (null: nothing is said of it).</summary>
        public Func<string> Language;
        /// <summary>A dedicated server: who is on in the file always plays (when somebody is there), whatever Auto says.</summary>
        public bool Server;
    }

    /// <summary>How one of them stands, for the page and the tools.</summary>
    public sealed record CrewStand(CrewSeat Seat, CrewMood Mood, DateTime? Until, string Why, string Said, int Steps, double Cost, long Read, long Written);

    public sealed class Crew : ICrew
    {
        readonly CrewOptions o;
        readonly object gate = new();
        readonly Dictionary<string, CrewMember> members = new(StringComparer.OrdinalIgnoreCase);
        readonly SemaphoreSlim opening = new(1, 1);
        Timer timer;
        int stepping;
        CrewBook book = new();
        DateTime fileTime;
        AgentGateway gateway;
        string gatewayToken;
        double spent;
        volatile bool here, stopped;
        DateTime gone = DateTime.UtcNow, idleSince = DateTime.UtcNow;

        public Crew(CrewOptions options)
        {
            o = options;
            Directory.CreateDirectory(o.Dir);
            Claude = o.Claude ?? new ClaudeCode(o.Log);
        }

        public ClaudeCode Claude { get; }
        ICrewClaude ICrew.Claude => Claude;
        public string Dir => o.Dir;
        internal string Work => o.Work;
        public string File => Path.Combine(o.Dir, "crew.json");
        internal string GatewayUrl => gateway?.Url;
        internal string GatewayToken => gatewayToken;
        /// <summary>What they have cost since the game started, at the API's prices (on a plan nobody pays that).</summary>
        public double Spent { get { lock (gate) return spent; } }
        /// <summary>Another game of this player's has them (they can only be in one).</summary>
        public bool Elsewhere { get; private set; }
        FileStream mine;
        /// <summary>Goes up with every change of the book.</summary>
        public int Revision { get; private set; }
        /// <summary>What is wrong with the file (it is not written over then), or null.</summary>
        public string FileTrouble { get; private set; }

        void Log(string m) => o.Log?.Invoke("[crew] " + m);

        // ---------------------------------------------------------------- the book

        /// <summary>Who they are (a copy).</summary>
        public CrewBook Book { get { lock (gate) return book.Clone(); } }

        /// <summary>Changes the book and writes it down. What the page shows follows at once, the players within a second.</summary>
        public void Edit(Action<CrewBook> change)
        {
            lock (gate)
            {
                ReadBook();   // (somebody else may have changed the file)
                change(book);
                Revision++;
                if (FileTrouble != null) return;
                try { CrewBook.WriteWhole(File, book.ToJson().ToJsonString(CrewBook.Pretty)); fileTime = System.IO.File.GetLastWriteTimeUtc(File); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log($"could not write {File}: {e.Message}"); }
            }
        }

        void ReadBook()
        {
            lock (gate)
            {
                try
                {
                    if (!System.IO.File.Exists(File)) return;
                    var t = System.IO.File.GetLastWriteTimeUtc(File);
                    if (t == fileTime) return;
                    fileTime = t;
                    book = CrewBook.Load(File);
                    FileTrouble = null;
                    Revision++;
                }
                catch (Exception e) { FileTrouble = e.Message; Log($"{File}: {e.Message}"); }
            }
        }

        // ---------------------------------------------------------------- starting and stopping

        /// <summary>Reads the book and starts looking after them.</summary>
        public void Start()
        {
            Take();
            ReadBook();
            // (in a game one plays they come by themselves only where that was asked for)
            if (!o.Server && !book.Auto && book.Seats.Any(s => s.On)) Edit(b => b.Seats.ForEach(s => s.On = false));
            _ = Claude.Look();
            timer = new Timer(_ => Step(), null, 200, 500);
        }

        /// <summary>Takes the crew for this game: a lock on a file, which goes with the game however it ends.</summary>
        void Take()
        {
            try { mine = new FileStream(Path.Combine(o.Dir, "crew.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { Elsewhere = true; return; }
            Elsewhere = false;
            ClearLeftovers();
        }

        /// <summary>A game that was cut off (the power, a crash) may have left a session behind: it has lost its game, and goes too.</summary>
        void ClearLeftovers()
        {
            foreach (var f in Directory.GetFiles(o.Dir, "*.json"))
                try
                {
                    if (System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(f)) is not System.Text.Json.Nodes.JsonObject st || (int?)st["claude"] is not { } pid) continue;
                    if (Alive(pid, st) is { } p && p.ProcessName is "claude" or "node") { Log($"a session left behind by a game that is gone (pid {pid}): stopped"); p.Kill(true); }
                }
                catch (Exception) { }
        }

        /// <summary>The process of that number, if it is one of then: numbers are given out again.</summary>
        static System.Diagnostics.Process Alive(int pid, System.Text.Json.Nodes.JsonObject st)
        {
            try
            {
                var p = System.Diagnostics.Process.GetProcessById(pid);
                double began = new DateTimeOffset(p.StartTime.ToUniversalTime()).ToUnixTimeSeconds();
                return began <= ((double?)st["updated"] ?? 0) + 2 ? p : null;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Everybody stops, at once: the game closes.</summary>
        public void Stop()
        {
            stopped = true;
            timer?.Dispose();
            if (Claude.State == ClaudeState.SigningIn) Claude.Cancel();
            List<CrewMember> all;
            lock (gate) all = members.Values.ToList();
            foreach (var m in all) m.StopNow();
            AgentGateway g;
            lock (gate) { g = gateway; gateway = null; }
            g?.Stop();
            foreach (var m in all) m.Wait(1500);
            mine?.Dispose();
        }

        /// <summary>Whether somebody is there to play with (the game says so all the time).</summary>
        public void Here(bool anyone)
        {
            if (anyone != here) gone = DateTime.UtcNow;
            here = anyone;
        }

        /// <summary>They are at home because nobody is there.</summary>
        public bool Alone => !here && DateTime.UtcNow - gone > o.Grace;

        // ---------------------------------------------------------------- looking after them

        CrewManner MannerOf(CrewSeat s) => new(book.SpokenBy(s, o.Language?.Invoke()), book.SayMax);

        void Step()
        {
            if (stopped || Interlocked.Exchange(ref stepping, 1) == 1) return;
            try
            {
                if (Elsewhere) Take();
                if (Elsewhere) return;
                ReadBook();
                bool play = here || (!Alone && members.Count > 0);
                lock (gate)
                {
                    foreach (var (name, m) in members.ToList())
                    {
                        if (m.Done) { members.Remove(name); continue; }
                        var s = book.Seat(name);
                        if (s != null) m.Speaks(MannerOf(s));
                        m.Listen();
                        if (s is not { On: true }) m.Leave("It is time to go home");
                        else if (!play) m.Leave("Everybody has gone in, and your day is done too");
                        else if (!string.Equals(s.Model, m.Model)) m.Leave("You are tired and need a short rest");   // (back at once, thinking with the other)
                    }
                    if (here && Claude.State == ClaudeState.SignedIn)
                        foreach (var s in book.Seats)
                        {
                            if (!s.On || members.ContainsKey(s.Name)) continue;
                            if (s.Until is { } u && DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= u) continue;
                            var m = members[s.Name] = new CrewMember(this, s, book, MannerOf(s));
                            Log($"{s.Name} comes to play ({s.Model})");
                            m.Start();
                        }
                    if (members.Count > 0) idleSince = DateTime.UtcNow;
                }
                // (a body started ahead for nobody holds a gigabyte)
                if (gateway != null && DateTime.UtcNow - idleSince > TimeSpan.FromSeconds(30) && opening.Wait(0))
                    try
                    {
                        AgentGateway g;
                        lock (gate) { g = members.Count == 0 ? gateway : null; if (g != null) gateway = null; }
                        if (g != null) { g.Stop(); Log("everybody is home"); }
                    }
                    finally { opening.Release(); }
            }
            catch (Exception e) { Log("? " + e); }
            finally { Volatile.Write(ref stepping, 0); }
        }

        /// <summary>Opens the gateway if it is not, and waits till it knows what a body can do. Null, or why not. (A member's thread.)</summary>
        internal string Ready(Func<bool> over)
        {
            if (Claude.State != ClaudeState.SignedIn) return Claude.Trouble ?? "nobody is signed in to Claude";
            while (!opening.Wait(200)) if (over()) return "stopped";
            try
            {
                if (stopped) return "stopped";
                if (gateway is not { Running: true })
                {
                    var (g, token, err) = o.Open();
                    if (err != null) return err;
                    g.SayMax = () => { lock (gate) return book.SayMax; };   // (as it is now)
                    lock (gate) { gateway = g; gatewayToken = token; }
                    if (stopped) { g.Stop(); return "stopped"; }
                }
            }
            catch (Exception e) { return e.Message; }
            finally { opening.Release(); }
            var known = gateway?.ToolsKnown(TimeSpan.FromMinutes(3));
            while (known != null && !known.Wait(200)) if (over()) return "stopped";
            return known?.Result == true ? null : "their copy of the game did not start";
        }

        internal void SendHome(string name) { try { gateway?.SendHome(name).Wait(5000); } catch (Exception) { } }
        internal int ChatWaiting(string name) { try { var t = gateway?.ChatWaiting(name); return t != null && t.Wait(2500) ? t.Result : 0; } catch (Exception) { return 0; } }
        internal void Spend(double usd) { lock (gate) spent += usd; }
        internal bool Broke(CrewBook asked)
        {
            // (the budget as it is now: it may have been raised while they rest)
            lock (gate) return Claude.PayPerUse && book.Budget > 0 && spent >= book.Budget;
        }

        // ---------------------------------------------------------------- for the page and the tools

        /// <summary>The names of those with a body in the game now.</summary>
        public IReadOnlyList<string> Playing => gateway?.Players.Where(p => p.Alive).Select(p => p.Name).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>();

        public List<CrewStand> Stands()
        {
            lock (gate)
                return book.Seats.Select(s => members.TryGetValue(s.Name, out var m) && !m.Done
                    ? new CrewStand(s.Clone(), m.Mood, m.Until, m.Why, m.Said, m.Steps, m.Cost, m.TokensNew + m.TokensRead + m.TokensWrite, m.TokensOut)
                    : new CrewStand(s.Clone(), CrewMood.Home, null, null, null, 0, 0, 0, 0)).ToList();
        }

        /// <summary>The fullest window of the plan, as they last heard of it (null: not yet).</summary>
        public double? Used { get { lock (gate) { var all = members.Values.Select(m => m.Used).Where(u => u != null).ToList(); return all.Count == 0 ? null : all.Max(); } } }

        public static string VoiceBox(string dir, string name) => Path.Combine(dir, "voice", name);

        /// <summary>Says something to one of them that nobody else hears (CrewText.Voice). They hear it at their next step, or when they come.</summary>
        public void Whisper(string name, string words)
        {
            if (string.IsNullOrWhiteSpace(words)) return;
            CrewBook.WriteWhole(Path.Combine(VoiceBox(o.Dir, name), $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}000000.txt"), words.Trim());
        }

        /// <summary>Gives somebody who is in the game another look. Whether they are.</summary>
        public Task<bool> Dress(string name, System.Text.Json.Nodes.JsonObject appearance) => gateway?.Dress(name, appearance) ?? Task.FromResult(false);
    }
}
