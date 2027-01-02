// An AI agent's player (docs/agents.md): what it hears (the inbox: chat, the toasts, what villagers and residents say near
// it; what players say in the chat also goes along with every tool's answer, Attach, and someone speaking to it ends a
// wait, Called: Model/Hearing.cs), how it walks (Navigator), what it writes down (AgentFeature.Notes.cs) and the agent's MCP tools (AgentTools.cs). In every game, so a tester can use look and
// walk_to too; in agent mode (--agent) it also keeps the frame rate down and quits when the gateway that started it is gone.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;

namespace Hearthwick.Agents
{
    [GameFeature("agent", 950)]
    public sealed partial class AgentFeature : Node, IGameFeature, IMcpState
    {
        public static AgentFeature Instance { get; private set; }

        /// <summary>Something the agent heard or saw happen.</summary>
        public sealed record Heard(long Seq, string Clock, string Kind, string From, string Text, bool Mine, double At);

        public Navigator Nav { get; private set; }
        /// <summary>What it does for a while by itself (gather, fish, mine, follow_player).</summary>
        public AgentJobs Jobs { get; private set; }
        /// <summary>Whether this body is stuck somewhere (the tool respawn).</summary>
        public readonly StuckWatch Stuck = new();
        public GameWorld World { get; private set; }
        readonly List<Heard> inbox = new();
        long seq, readUpTo;
        /// <summary>What was said to it, whether it can have read it, whether it has answered.</summary>
        readonly Model.Hearing hearing = new();
        static double Now => Godot.Time.GetTicksMsec() / 1000.0;
        /// <summary>The other agents playing through the same gateway (it says so, agent_peers): their chat ends a wait
        /// only when it names this player, so agents do not keep breaking off for each other.</summary>
        public readonly HashSet<string> Peers = new(StringComparer.OrdinalIgnoreCase);
        double parentCheck;
        int parentPid;
        /// <summary>How far away a villager can be heard (metres).</summary>
        public const float Hearing = 22f;
        const int InboxMax = 400;

        public void Init(GameWorld w)
        {
            World = w;
            Instance = this;
            Nav = new Navigator(w);
            Jobs = new AgentJobs(this);
            ProcessMode = ProcessModeEnum.Always;
            Events.On(Events.Toast, o => { if (o is string s) Add("notice", null, s); });
            Events.On(Events.Spoke, o =>
            {
                if (o is Speech sp && sp.Who != null && IsInstanceValid(sp.Who) && sp.Who.GlobalPosition.DistanceTo(w.Player.GlobalPosition) < Hearing)
                    Add("speech", sp.Name, sp.Text);
            });
            Events.On(Events.ModeChanged, o => { if (o is GameMode m && m != GameMode.Play) Nav.Stop("left play mode"); });
            Events.On(Events.AppearanceChanged, _ => SaveIdentity());
            if (NetFeature.Instance is NetFeature net)
                net.ChatLine += (name, text) => Add(name == null ? "server" : "chat", name, text, name != null && name == net.MyName);
            if (AgentMode.Active)
            {
                Engine.MaxFps = (int)Args.GetFloat("agent-fps", 30);
                parentPid = (int)Args.GetFloat("agent-parent", 0);
                // the way finder's map of the world, ready by the time the agent first walks
                _ = Navigator.Map(w);
                GD.Print($"[agent] agent mode{(AgentMode.Fair ? "" : " (cheats allowed)")}, {Engine.MaxFps} fps{(parentPid > 0 ? $", gateway pid {parentPid}" : "")}");
            }
        }

        public override void _ExitTree()
        {
            if (Instance == this) Instance = null;
        }

        public void Tick(double dt) { }

        public override void _Process(double delta)
        {
            // (before the world is ready too: a spare body still generating should not outlive its gateway)
            if (parentPid > 0)
            {
                parentCheck -= delta;
                if (parentCheck <= 0)
                {
                    parentCheck = 2;
                    if (!ProcessAlive(parentPid)) { GD.Print("[agent] the gateway is gone: quitting"); GetTree().Quit(); return; }
                }
            }
            if (World == null || !World.Ready) return;
            if (!GetTree().Paused) { Nav.Tick((float)delta); Jobs.Tick(); Stuck.Tick(World.Player, (float)delta); }
        }

        static bool ProcessAlive(int pid)
        {
            try { var p = System.Diagnostics.Process.GetProcessById(pid); return !p.HasExited; }
            catch (Exception) { return false; }
        }

        // ---- the inbox

        void Add(string kind, string from, string text, bool mine = false)
        {
            var h = new Heard(++seq, World?.Time.Clock ?? "", kind, from, text, mine, Now);
            inbox.Add(h);
            if (inbox.Count > InboxMax) inbox.RemoveRange(0, inbox.Count - InboxMax);
            if (mine) { hearing.Spoke(h.Seq); return; }
            bool peer = Peers.Contains(from ?? "");
            if (kind == "chat" && peer) hearing.OtherAnswered();
            // (a person who names nobody, or this player, waits for an answer; two agents could go on answering each other for ever)
            var to = kind == "chat" && !peer ? Model.Hearing.Whom(text, NetFeature.Instance?.MyName, OtherNames(from)) : Model.Hearing.To.SomebodyElse;
            hearing.Heard(h.Seq, h.At, from, text, calls: ForMe(h), asks: to != Model.Hearing.To.SomebodyElse, mine: to == Model.Hearing.To.Me || Peers.Count == 0);
        }

        IEnumerable<string> OtherNames(string but) =>
            (NetFeature.Instance?.Others.Select(o => o.PlayerName) ?? Array.Empty<string>()).Concat(Peers).Where(n => n != null && !n.Equals(but, StringComparison.OrdinalIgnoreCase));

        /// <summary>Word of a trade with another player (PlayerTrade/): it reaches the agent as a line spoken to it does.</summary>
        public void HearTrade(string with, string text) => Add("trade", with, text);

        /// <summary>What came in since the last read (not the agent's own lines); mark: they count as read now.</summary>
        public List<Heard> Unread(bool mark)
        {
            var l = inbox.Where(h => h.Seq > readUpTo && !h.Mine).ToList();
            if (mark) { readUpTo = seq; hearing.ShownAll(); }
            return l;
        }

        public long Seq => seq;
        /// <summary>Forgets what was heard (a new player: agent_join).</summary>
        public void ClearInbox() { inbox.Clear(); readUpTo = seq; hearing.Clear(seq); }
        public IEnumerable<Heard> Since(long s) => inbox.Where(h => h.Seq > s && !h.Mine);

        // ---- the chat

        /// <summary>What wants this player's attention: a person's chat line (not another agent's), one naming it, or word of a
        /// trade with it, whoever it is with.</summary>
        public bool ForMe(Heard h)
        {
            if (h.Mine) return false;
            if (h.Kind == "trade") return true;
            if (h.Kind != "chat") return false;
            if (!Peers.Contains(h.From ?? "")) return true;
            string me = NetFeature.Instance?.MyName;
            return !string.IsNullOrEmpty(me) && Regex.IsMatch(h.Text ?? "", $@"\b{Regex.Escape(me)}\b", RegexOptions.IgnoreCase);
        }

        /// <summary>Somebody spoke to this player and it cannot have read that yet, or read it and did something else: what takes long
        /// ends now (a wait, a walk, a job's), so that it can answer.</summary>
        public bool Called => hearing.Called(Now);

        /// <summary>A tool of the agent's begins (McpHost), asked for at this time (the engine's ticks, ms).</summary>
        public void Begins(ulong asked) => hearing.Begins(asked / 1000.0);

        /// <summary>The player whose chat was last meant for this one (null: nobody yet).</summary>
        public string LastSpeaker => inbox.LastOrDefault(h => h.Kind == "chat" && ForMe(h))?.From;

        /// <summary>The chat lines for this player that it has not been shown yet (agent_info: the gateway asks between
        /// turns), and those it was shown last and left without an answer.</summary>
        public int ChatWaiting => inbox.Count(h => h.Seq > hearing.Shown && ForMe(h)) + hearing.LeftUnanswered(Now);

        /// <summary>What was said these last minutes, for a fresh conversation that takes the body over and remembers none of it.</summary>
        JsonArray Lately()
        {
            double now = Now;
            var waiting = hearing.Owed(now).Select(l => l.Seq).ToHashSet();
            return new(inbox.Where(h => h.Kind == "chat" && now - h.At < 360).TakeLast(12)
                .Select(h => (JsonNode)$"{(h.Mine ? "you" : h.From + (Peers.Contains(h.From ?? "") ? " (lives here)" : ""))}, {now - h.At:0} seconds ago: {h.Text}{(waiting.Contains(h.Seq) ? " (not answered yet)" : "")}").ToArray());
        }

        /// <summary>After every tool an agent calls (McpHost): the players' chat since the last answer goes along with this
        /// one, so the agent hears it without asking.</summary>
        public void Attach(McpToolResult r)
        {
            long shown = hearing.Shown;
            var l = inbox.Where(h => h.Seq > shown && h.Kind is "chat" or "trade" && !h.Mine).ToList();
            var passed = hearing.Answers(Now);
            if (passed.Count > 0)
            {
                string again = string.Join(" ", passed.Select(x => $"{x.From} said{(x.Mine ? " to you" : "")}: \"{x.Text}\"."))
                    + " You have not answered yet: say something now, before anything else, and do what they ask. (Only if it was not meant for you, or needs no answer, go on.)";
                r.AddNote("waiting_for_your_answer", again, again);
            }
            if (l.Count == 0) return;
            var lines = l.Select(h => h.Kind == "trade" ? $"(trade) {h.Text}" : $"{h.From}{(Peers.Contains(h.From ?? "") ? " (lives here)" : "")}: {h.Text}").ToList();
            AttachNotes(r, l.Select(h => h.From));
            r.AddNote("chat", new JsonArray(lines.Select(x => (JsonNode)x).ToArray()), "Chat since your last step:\n" + string.Join("\n", lines));
        }

        public static JsonObject Json(Heard h)
        {
            var o = new JsonObject { ["at"] = h.Clock, ["kind"] = h.Kind, ["text"] = h.Text };
            if (h.From != null) o["from"] = h.From;
            if (h.Kind == "chat" && Instance?.Peers.Contains(h.From ?? "") == true) o["lives_here"] = true;
            return o;
        }

        // ---- who the agent is (its own file next to its journal: the look it comes back with)

        /// <summary>The file that keeps the agent's look (set by agent_join), or null.</summary>
        public string IdentityFile { get; set; }

        public void SaveIdentity()
        {
            if (IdentityFile != null && World != null) SaveLook(IdentityFile, World.Player.Appearance);
        }

        /// <summary>Writes the look down that a player of this file comes with (AgentTools.LookOf reads it).</summary>
        public static void SaveLook(string file, Characters.Appearance look)
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                var doc = new JsonObject
                {
                    ["version"] = 1, ["game"] = GameInfo.Title, ["agent"] = true,
                    ["player"] = new JsonObject { ["appearance"] = look.ToJson() },
                };
                System.IO.File.WriteAllText(file, doc.ToJsonString(McpJson.Pretty));
            }
            catch (Exception e) { GD.PrintErr($"[agent] could not write {file}: {e.Message}"); }
        }

        // ---- walking for a tool, and using things the way a player does

        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
        public Vector3 Me => World.Player.Riding is Node3D r ? r.GlobalPosition : World.Player.GlobalPosition;

        /// <summary>Walks to a point (goal may move) until within `within`; throws with the reason when it cannot. Farther
        /// than maxDist is refused (walk_to is for long ways: it goes on in the background).</summary>
        public async Task WalkTo(McpCtx c, Func<Vector3?> goal, float within, string name, double timeout = 300, bool stopAtWater = false, float maxDist = 150f, Pace pace = Pace.Run)
        {
            var g = goal() ?? throw new McpToolException($"{name}: nowhere to be found");
            float d = Flat(g - Me);
            // (on another floor one is not there yet)
            if (d <= within && Mathf.Abs(g.Y - Me.Y) < 2f) return;
            if (d > maxDist) throw new McpToolException($"{name} is {d:0} m away: walk_to it first (it keeps walking in the background), then try again");
            Nav.Go(goal, within, pace, name, stopAtWater);
            try { await c.WaitUntil(() => !Nav.Busy || Interrupts(c) && goal() is Vector3 to && Flat(to - Me) > 8f, timeout, "walking to " + name); }
            catch (Exception) { Nav.Stop("gave up"); throw; }
            if (Nav.Busy) throw new McpToolException($"someone spoke to you (see chat): you are still on your way to {name}. say to answer, then do this again if you still want to (stop stops)");
            if (Nav.State == NavState.Failed) throw new McpToolException($"could not walk to {name}: {Nav.Why}");
        }

        /// <summary>Somebody speaks to the agent while this tool takes its time (a job has no answer to give: it goes on).</summary>
        public bool Interrupts(McpCtx c) => c.Agents && Called;

        /// <summary>Waits for something that can take long (a train), till somebody speaks to the agent.</summary>
        public async Task WaitFor(McpCtx c, Func<bool> cond, double timeout, string what)
        {
            await c.WaitUntil(() => cond() || Interrupts(c), timeout, what);
            if (!cond()) throw new McpToolException($"someone spoke to you (see chat): {what} is still to come. say to answer, then do this again if you still want to");
        }

        /// <summary>Walks up to a piece of furniture: to where one stands to use it, on its floor.</summary>
        public async Task WalkUpTo(McpCtx c, Household.UseSpot s)
        {
            var nav = World.Feature<Villagers.ResidentsFeature>()?.NavOf(s.Lot);
            // (hemmed in on all sides: as near as one gets, which may be near enough to reach over)
            var at = nav == null ? null : s.Stand(nav, Me);
            string name = "the " + s.Info.Name;
            if (at is Vector3 stand)
            {
                try { await WalkTo(c, () => stand, 0.45f, name); return; }
                catch (McpToolException) when (World.Player.OnLadder == null)
                {
                    if (InReach(s)) return;
                    // (a step short of there, round something: up to the thing itself, from whatever side)
                    if (Flat(s.At.Origin - Me) > 5f || Mathf.Abs(s.At.Origin.Y - Me.Y) > 2f) throw;
                }
            }
            await WalkTo(c, () => s.At.Origin, s.InteractRadius - 0.3f, name);
        }

        /// <summary>Turns to face a point, as a player turns round (a few frames).</summary>
        public async Task FaceTowards(McpCtx c, Vector3 p)
        {
            var d = p - World.Player.GlobalPosition;
            if (Flat(d) < 0.05f) return;
            Nav.Face(Mathf.Atan2(-d.X, -d.Z));
            await c.WaitUntil(() => !Nav.Turning, 3, "turning round");
        }

        /// <summary>Is this thing in reach for the interact key (as GameWorld.UpdateFocus asks)?</summary>
        public bool InReach(IInteractable it)
        {
            var p = Me;
            var ip = it.InteractPoint;
            bool riding = World.Player.Riding != null;
            if (riding && !it.WhileRiding) return false;
            return Flat(ip - p) <= it.InteractRadius + (riding ? 1.5f : 0f) && Mathf.Abs(ip.Y - p.Y) <= 3f && it.CanInteract(World.Player);
        }

        /// <summary>Walks up to a thing, turns to it and presses E on it. Throws when it cannot be used.</summary>
        public async Task Use(McpCtx c, IInteractable it, string name, float maxDist = 150f)
        {
            if (it is Household.UseSpot spot) { if (!InReach(it)) await WalkUpTo(c, spot); }
            else if (!InReach(it))
            {
                float within = Math.Max(0.6f, it.InteractRadius * 0.55f);
                await WalkTo(c, () => it.InteractPoint, within, name, maxDist: maxDist);
            }
            if (World.Player.Riding == null && World.Player.Seated == null) await FaceTowards(c, it.InteractPoint);
            if (!InReach(it)) throw new McpToolException($"{name}: cannot use it now ({it.InteractPrompt ?? "nothing to do"})");
            World.Interact(it);
            await c.Frames(3);
        }

        /// <summary>The nearest interactable thing that matches (with a prompt), within radius of a point.</summary>
        public IInteractable FindNear(Func<IInteractable, bool> match, Vector3 near, float radius)
        {
            IInteractable best = null; float bd = radius;
            foreach (var it in World.Interactables)
            {
                string pr;
                try { pr = it.InteractPrompt; } catch { continue; }
                if (string.IsNullOrEmpty(pr) || !match(it)) continue;
                float d = Flat(it.InteractPoint - near);
                if (d <= bd) { bd = d; best = it; }
            }
            return best;
        }

        // ---- MCP

        public string StateKey => "agent";

        public JsonNode McpState() => new JsonObject
        {
            ["agent_mode"] = AgentMode.Active, ["fair"] = AgentMode.Fair,
            ["walking"] = Nav.State.ToString(), ["to"] = Nav.TargetName, ["why"] = Nav.Why,
            ["job"] = Jobs.State,
            ["remaining_m"] = Nav.Busy ? Math.Round(Nav.Remaining) : null,
            ["unread"] = Unread(false).Count,
            ["chat_waiting"] = ChatWaiting,
            ["peers"] = new JsonArray(Peers.Select(p => (JsonNode)p).ToArray()),
        };

        public void RegisterMcp(McpRegistry r) { AgentTools.Register(r, this); Jobs.Register(r); RegisterNotes(r); }
    }
}
