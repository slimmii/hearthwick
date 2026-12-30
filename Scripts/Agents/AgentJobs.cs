// Jobs: things an agent sets its player to do for a while by itself (docs/agents.md), so that what takes a player no thought takes the
// agent no steps: gather (AgentJobs.Gather.cs), fish (.Fish.cs), mine (.Mine.cs), follow_player (.Follow.cs), guide_player (.Guide.cs), climb_to (.Climb.cs)
// and glide_to (.Glide.cs). A job is done with the same legs, hands and keys as
// the agent's own steps: it walks (Navigator), swims, rows and digs, and it knows no more than the agent's other tools tell.
//
// A job goes on in the game after its tool has answered. The tool waits for it, but not for ever: until it is done, until wait_s, or
// until somebody speaks to the player, so people are answered as soon as ever; called again without arguments it waits on. Whatever else
// the agent does with its body meanwhile (walk_to, interact, ...) puts the job down first (Before, asked by McpHost); looking, listening
// and talking do not. How it ended goes along with the next answer if nobody was waiting (Attach).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        /// <summary>How long a tool waits for its job if it is not told (an MCP client gives up on a call after five minutes).</summary>
        const double WaitFor = 120, WaitMost = 240;

        /// <summary>One job, as it goes.</summary>
        sealed class Job
        {
            public string Name;
            public readonly CancellationTokenSource Cancel = new();
            public McpCtx C;
            public Task Run;
            /// <summary>What it is at (a few words), and what has come of it (counts, for the answer).</summary>
            public string Doing = "beginning";
            public readonly SortedDictionary<string, int> Got = new();
            public readonly JsonObject More = new();
            /// <summary>What went wrong on the way and may matter, once each.</summary>
            public readonly List<string> Notes = new();
            /// <summary>Something the agent had better know now (the tool stops waiting for it), told once.</summary>
            public string Call;
            /// <summary>Why it ended (null: it goes on), and whether that is what was asked for.</summary>
            public string Ended;
            public bool Done;
            /// <summary>Said why it is put down (Cancel).</summary>
            public string PutDown;
            /// <summary>The agent has been told how it ended.</summary>
            public bool Told;
            public readonly ulong Since = Godot.Time.GetTicksMsec();
            public void Add(string what, int n = 1) => Got[what] = Got.GetValueOrDefault(what) + n;
            public int All => Got.Values.Sum();
            public void Note(string s) { if (Notes.Count < 6 && !Notes.Contains(s)) Notes.Add(s); }
        }

        readonly AgentFeature f;
        Job job;   // the one that goes on, or the last one
        GameWorld W => f.World;
        PlayerCharacter P => W.Player;
        Bag Bag => W.Feature<BagFeature>()?.Bag;

        public AgentJobs(AgentFeature feature) { f = feature; }

        public bool Running => job is { Ended: null };
        /// <summary>For look, game_state: what goes on.</summary>
        public JsonNode State => Running ? new JsonObject { ["job"] = job.Name, ["doing"] = job.Doing, ["got"] = Counts(job.Got) } : null;

        static JsonObject Counts(IEnumerable<KeyValuePair<string, int>> l) => new(l.Select(e => KeyValuePair.Create(e.Key, (JsonNode)e.Value)));
        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        // ---------------------------------------------------------------- beginning, waiting, ending

        void Start(string name, Func<Job, Task<string>> work)
        {
            var j = new Job { Name = name };
            j.C = new McpCtx(j.Cancel.Token);
            job = j;
            j.Run = Work(j, work);
        }

        async Task Work(Job j, Func<Job, Task<string>> work)
        {
            try { j.Ended = await work(j) ?? "done"; j.Done = true; }
            catch (OperationCanceledException) { j.Ended = j.PutDown ?? "stopped"; }
            catch (McpToolException e) { j.Ended = e.Message; }
            catch (Exception e)
            {
                GD.PrintErr($"[agent] job {j.Name} threw: {e}");
                j.Ended = $"it failed: {e.GetType().Name}: {e.Message}";
            }
            finally
            {
                if (!j.Done) f.Nav.Stop(j.Ended);
                LetGo();
                W.Feature<Dwarves.MineFeature>()?.DigAt(-1);
                if (P.Riding is Boats.Boat b) b.AutoUntil = 0;
            }
        }

        /// <summary>Ends the job that goes on, if there is one, and waits till its hands are off the keys.</summary>
        public async Task End(string why)
        {
            if (!Running) return;
            Break(why);
            // (it notices within a frame or two; its own context is cancelled, so not with that)
            for (int i = 0; i < 30 && !job.Run.IsCompleted; i++) await McpHost.NextFrame();
        }

        void Break(string why) { if (!Running || job.PutDown != null) return; job.PutDown = why; job.Cancel.Cancel(); }

        /// <summary>Every frame: what a player cannot go on working through.</summary>
        public void Tick()
        {
            if (!Running) return;
            KeepTrail();
            if (P.Fainted) Break("you fainted");
            else if (W.Mode != GameMode.Play) Break($"you are in {W.Mode} mode");
            else if (W.Feature<PlayerTrade.PlayerTradeFeature>() is { IsOpen: true }) Break("a player opened a trade with you");
        }

        /// <summary>The tools that go with a job: they look or talk, or are about the job itself. Those here act though they do not say so
        /// (McpTool's ReadOnly).</summary>
        static readonly HashSet<string> quiet = new() { "say", "inbox", "wait", "mine_state", "stop", "net_chat", "remember", "recall", "forget" };
        static readonly HashSet<string> acting = new() { "fish_cast", "fish_pull", "fish_keep", "seat_sit", "seat_stand", "pet_do", "agent_join", "agent_leave" };

        /// <summary>Before a tool runs: a job is put down for whatever moves the player's body otherwise.</summary>
        public async Task Before(McpTool tool, McpArgs a)
        {
            if (!Running || tool.Name == job.Name || quiet.Contains(tool.Name)) return;
            if (!acting.Contains(tool.Name) && (tool.Info.ReadOnly || tool.Name.StartsWith("agent_"))) return;
            // (only waiting for a walk: there is the job's to wait for)
            if (tool.Name == "walk_to" && !a.Has("to") && !a.Has("x")) return;
            await End($"put down for {tool.Name}");
        }

        /// <summary>After a tool: how a job ended that nobody was told of yet.</summary>
        public void Attach(McpToolResult r)
        {
            if (job is not { Ended: not null, Told: false }) return;
            job.Told = true;
            var o = Answer(job, false);
            r.AddNote("job", o, $"Your {job.Name} job ended: " + o.ToJsonString(McpJson.Compact));
        }

        JsonObject Answer(Job j, bool spoken)
        {
            var o = new JsonObject { ["job"] = j.Name, ["state"] = j.Ended == null ? "going on" : j.Done ? "done" : "ended early" };
            if (j.Ended != null) o["why"] = j.Ended; else o["doing"] = j.Doing;
            if (j.Got.Count > 0) o["got"] = Counts(j.Got);
            foreach (var (k, v) in j.More) o[k] = v?.DeepClone();
            o["seconds"] = (Godot.Time.GetTicksMsec() - j.Since) / 1000;
            if (j.Notes.Count > 0) o["notes"] = new JsonArray(j.Notes.Select(n => (JsonNode)n).ToArray());
            if (j.Call != null) { if (j.Ended == null) o["attention"] = j.Call; j.Call = null; }
            if (j.Ended == null)
                o["note"] = spoken ? $"someone spoke to you (see chat); the job goes on: say to answer, {j.Name} with no arguments waits for it again, stop ends it"
                    : $"it goes on by itself: {j.Name} with no arguments waits for it, stop ends it, any other thing you do puts it down";
            else o["at"] = McpCtx.V3(f.Me);
            return o;
        }

        /// <summary>What the job's tool does: begins one (or goes on with the one there is, without arguments), then waits for it.</summary>
        async Task<McpToolResult> Tool(McpCtx c, McpArgs a, string name, Func<Func<Job, Task<string>>> make)
        {
            Job before = null;
            bool asks = a.Raw.Any(e => e.Key is not ("wait_s" or "timeout_s") && e.Value != null);
            if (asks || !(Running && job.Name == name || job is { Told: false, Ended: not null } && job.Name == name))
            {
                if (W.Mode != GameMode.Play) throw new McpToolException($"you are in {W.Mode} mode (build_exit first)");
                if (P.Fainted) throw new McpToolException("you have fainted: wait till you come to");
                if (P.Spirit != null) throw new McpToolException("you are an animal just now: hop_back first");
                var work = make();   // (throws what is wrong with the arguments, before anything else is given up)
                await End("another job began");
                before = job is { Told: false } ? job : null;
                f.Nav.Stop(name);
                Start(name, work);
            }
            var j = job;
            double wait = Math.Min(a.Num("wait_s", WaitFor), WaitMost);
            ulong t0 = Godot.Time.GetTicksMsec();
            long since = f.Seq;
            while (j.Ended == null && (Godot.Time.GetTicksMsec() - t0) / 1000.0 < wait && !f.SpokenTo(since) && j.Call == null) await c.Frames(1);
            if (j.Ended != null) j.Told = true;
            var o = Answer(j, f.SpokenTo(since));
            // (what came of the one it took the place of)
            if (before != null) o["before"] = Answer(before, false);
            return McpToolResult.Compact(o);
        }

        static (string, JsonObject) WaitArg => ("wait_s", S.Num("How long to wait for it, seconds (default 120); it goes on after that.", 0, WaitMost));

        public void Register(McpRegistry r)
        {
            RegisterGather(r);
            RegisterFish(r);
            RegisterMine(r);
            RegisterFollow(r);
            RegisterGuide(r);
            RegisterClimb(r);
            RegisterGlide(r);
        }

        // ---------------------------------------------------------------- what the jobs have in common

        readonly HashSet<string> held = new();
        void Hold(string action, bool on)
        {
            if (on == held.Contains(action)) return;
            if (on) { held.Add(action); Input.ActionPress(Names.Of(action)); } else { held.Remove(action); Input.ActionRelease(Names.Of(action)); }
        }
        void LetGo() { foreach (var a in held.ToList()) Hold(a, false); }

        /// <summary>Onto one's feet: off a seat, off a horse.</summary>
        async Task OnFoot(Job j)
        {
            if (P.Seated != null) { P.StandUp(); await j.C.WaitUntil(() => P.Seated == null && !P.Sitting, 5, "standing up"); }
            if (P.Riding is Horses.Horse) { W.Feature<Horses.HorsesFeature>()?.Dismount(); await j.C.Frames(10); }
            if (P.Riding != null && P.Riding is not Boats.Boat) throw new McpToolException("you are riding: get off first");
            if (P.OnLadder != null) throw new McpToolException("you are on a ladder: get off it first");
        }

        /// <summary>Walks somewhere, as long as it is worth it. Null when there, or why not.</summary>
        async Task<string> Walk(Job j, Func<Vector3> to, float within, string name, Func<bool> worth = null, bool dry = false, double most = 420)
        {
            if (Flat(to() - f.Me) <= within && Mathf.Abs(to().Y - f.Me.Y) < 2.5f) return null;
            f.Nav.Go(() => to(), within, Pace.Run, name, dry);
            ulong end = Godot.Time.GetTicksMsec() + (ulong)(most * 1000);
            while (f.Nav.Busy)
            {
                if (worth?.Invoke() == false) { f.Nav.Stop("no longer worth it"); return "it is gone"; }
                if (Godot.Time.GetTicksMsec() > end) { f.Nav.Stop("too long"); return "it took too long"; }
                await j.C.Frames(1);
            }
            return f.Nav.State == NavState.Failed ? f.Nav.Why ?? "no way there" : null;
        }
    }
}
