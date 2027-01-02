// The MCP server inside the running game (docs/mcp.md), so an MCP client such as Claude Code can play-test it: look
// (screenshots), move, ride, build, change the time, inspect state. Started with --mcp[=port] (default 8767) or HW_MCP.
// HTTP on a background thread (Protocol/, bound to 127.0.0.1); every tool runs on the Godot main thread, one at a time,
// pumped by a node on the root; tools are async and can wait for frames / seconds. Tools come from McpRegistry: the
// core set (CoreTools.cs) plus every feature's RegisterMcp.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.Mcp
{
    public sealed class McpTool
    {
        public McpToolInfo Info;
        public Func<McpCtx, McpArgs, Task<McpToolResult>> Run;
        public double TimeoutSec = 120;
        /// <summary>It does not wait for the tool that is at work: it runs beside it (the gateway's, which must get through at any time).</summary>
        public bool Aside;
        public string Name => Info.Name;
    }

    public sealed class McpRegistry
    {
        public readonly List<McpTool> Tools = new();
        public McpTool Find(string name) => Tools.FirstOrDefault(t => t.Name == name);

        public McpTool Add(string name, string description, JsonObject schema, Func<McpCtx, McpArgs, Task<McpToolResult>> run, bool mutates = false, double timeout = 120)
        {
            if (Find(name) != null) throw new InvalidOperationException("duplicate MCP tool " + name);
            schema ??= McpSchema.Object();
            if (schema["properties"] is JsonObject props && !props.ContainsKey("timeout_s"))
                props["timeout_s"] = McpSchema.Num($"How long to wait for the result, seconds (default {timeout:0}).", 1, 3600);
            var t = new McpTool
            {
                Info = new McpToolInfo { Name = name, Description = description, InputSchema = schema, ReadOnly = !mutates },
                Run = run, TimeoutSec = timeout,
            };
            Tools.Add(t);
            return t;
        }

        public McpTool AddSync(string name, string description, JsonObject schema, Func<McpCtx, McpArgs, McpToolResult> run, bool mutates = false)
            => Add(name, description, schema, (c, a) => Task.FromResult(run(c, a)), mutates);

        public const string Instructions =
            "Hearthwick: a cozy medieval village builder (Godot). You can play-test it: get_screenshot shows the window; game_state tells " +
            "where everything is. Coordinates are world metres: x east, z south (north is -z), y up. The player walks with input_hold " +
            "(actions like move_forward, sprint, jump), or teleports with player_teleport. Lots are building plots (lot_list); build with " +
            "build_room / build_opening / build_prop or a whole template with build_template, see the result with camera_focus + get_screenshot. " +
            "Horses: horse_list, horse_mount. Time: time_set. ui_list / ui_click reach any button of the UI.";
    }

    public static class McpHost
    {
        public const int DefaultPort = 8767;
        static readonly McpServerRunner runner = new();
        static McpPump pump;
        public static bool Running => runner.Running;
        public static string Url => runner.Url;
        public static McpRegistry Registry { get; private set; }
        /// <summary>Tool code is running right now (on the main thread, inside the pump): what it does, a tool does
        /// (Agents.AgentMode.Guard tells a tool's teleport from the game's own).</summary>
        public static bool InToolCode { get; private set; }

        sealed class Work
        {
            public string Name;
            public JsonObject Args;
            public McpTool Tool;
            public TaskCompletionSource<McpToolResult> Done;
            public CancellationTokenSource Cancel;
            public ulong Asked;
        }

        static readonly ConcurrentQueue<Work> queue = new(), aside = new();

        /// <summary>Breaks off the tool that is at work (its player leaves).</summary>
        public static void BreakOff() => current?.Cancel.Cancel();
        static Work current;
        static readonly List<TaskCompletionSource<bool>> frameWaiters = new();
        static readonly object frameLock = new();

        public static void StartOnLaunch(SceneTree tree, IReadOnlyDictionary<string, string> args)
        {
            string env = System.Environment.GetEnvironmentVariable("HW_MCP");
            if (!args.ContainsKey("mcp") && string.IsNullOrEmpty(env)) return;
            int port = DefaultPort;
            if (args.TryGetValue("mcp", out var a) && a.Length > 0 && !int.TryParse(a, out port)) { GD.PrintErr($"[mcp] --mcp={a}: not a port"); return; }
            if (!args.ContainsKey("mcp") && !int.TryParse(env, out port)) port = DefaultPort;
            string token = args.TryGetValue("mcp-token", out var t) && t.Length > 0 ? t : System.Environment.GetEnvironmentVariable("HW_MCP_TOKEN");
            Start(tree, port, token);
        }

        public static string Start(SceneTree tree, int port, string token)
        {
            if (runner.Running) runner.Stop();
            Registry = new McpRegistry();
            CoreTools.Register(Registry);
            foreach (var f in GameWorld.Current?.Features ?? new List<IGameFeature>())
            {
                try { f.RegisterMcp(Registry); }
                catch (Exception e) { GD.PrintErr($"[mcp] {f.GetType().Name}.RegisterMcp: {e}"); }
            }
            bool agent = Agents.AgentMode.Active;
            if (Agents.AgentMode.Fair)
            {
                // an agent's game: the tester's shortcuts go, the tools that would carry the player are walked instead
                Registry.Tools.RemoveAll(t => !Agents.AgentMode.Visible(t.Name));
                Agents.AgentTools.Fair(Registry);
                var unreviewed = Agents.AgentMode.Unreviewed(Registry.Tools.Select(t => t.Name)).ToList();
                if (unreviewed.Count > 0) GD.Print($"[agent] tools not yet looked at for fair play (let through): {string.Join(", ", unreviewed)}");
            }
            var core = new McpServerCore
            {
                Token = string.IsNullOrEmpty(token) ? null : token,
                ServerVersion = GameInfo.Version,
                Instructions = agent ? Agents.AgentMode.Instructions : McpRegistry.Instructions,
                Log = m => GD.Print("[mcp] " + m),
            };
            foreach (var t in Registry.Tools) core.Tools.Add(t.Info);
            core.Resources.Add(new McpResourceInfo { Uri = "hearthwick://game/state", Name = "game_state", Description = "The game's state (the game_state tool)." });
            core.Invoke = InvokeAsync;
            core.ReadResource = async uri =>
            {
                var r = await InvokeAsync("game_state", new JsonObject());
                return r.Content.Count > 0 ? r.Content[0]["text"]?.GetValue<string>() ?? "" : "";
            };
            string error = runner.Start(core, port);
            if (error != null) { GD.PrintErr($"[mcp] could not start on 127.0.0.1:{port}: {error}"); return error; }
            pump = new McpPump { Name = "McpPump", ProcessMode = Node.ProcessModeEnum.Always, ProcessPriority = -3000 };
            Core.Copies.Root(tree).CallDeferred(Node.MethodName.AddChild, pump);
            GD.Print($"[mcp] MCP server listening on {runner.Url} ({Registry.Tools.Count} tools{(core.Token != null ? ", bearer token required" : "")})");
            GD.Print($"[mcp] connect Claude Code with: {McpServerSettings.ClaudeCommand(port, null)}");
            return null;
        }

        static async Task<McpToolResult> InvokeAsync(string name, JsonObject args)
        {
            if (!runner.Running) return McpToolResult.Error("the MCP server is stopping");
            var tool = Registry?.Find(name);
            if (tool == null) return McpToolResult.Error("unknown tool " + name);
            var work = new Work
            {
                Name = name, Args = args, Tool = tool,
                Done = new TaskCompletionSource<McpToolResult>(TaskCreationOptions.RunContinuationsAsynchronously),
                Cancel = new CancellationTokenSource(), Asked = Godot.Time.GetTicksMsec(),
            };
            double timeout = tool.TimeoutSec;
            if (args.TryGetPropertyValue("timeout_s", out var tn) && tn is JsonValue tv && tv.TryGetValue(out double ts) && ts > 0) timeout = Math.Min(ts, 3600);
            (tool.Aside ? aside : queue).Enqueue(work);
            var finished = await Task.WhenAny(work.Done.Task, Task.Delay(TimeSpan.FromSeconds(timeout)));
            if (finished != work.Done.Task)
            {
                work.Cancel.Cancel();
                return McpToolResult.Error($"{name} timed out after {timeout:0} s");
            }
            return await work.Done.Task;
        }

        internal static void Pump()
        {
            List<TaskCompletionSource<bool>> due = null;
            lock (frameLock)
            {
                if (frameWaiters.Count > 0) { due = new List<TaskCompletionSource<bool>>(frameWaiters); frameWaiters.Clear(); }
            }
            // (the tools' continuations run inline here: while they do, InToolCode says so)
            InToolCode = true;
            try
            {
                if (due != null) foreach (var w in due) w.TrySetResult(true);
                while (aside.TryDequeue(out var now)) _ = Run(now);
                // (while a game is put into the world nobody asks it anything; a tool that started that is current)
                if (current != null || Main.Instance?.Busy == true || !queue.TryDequeue(out var work)) return;
                current = work;
                _ = Run(work);
            }
            finally { InToolCode = false; }
        }

        static async Task Run(Work work)
        {
            var sw = Stopwatch.StartNew();
            McpToolResult result;
            bool agents = Agents.AgentMode.Active && !work.Name.StartsWith("agent_");
            var ctx = new McpCtx(work.Cancel.Token) { Agents = agents };
            if (agents) Agents.AgentFeature.Instance?.Begins(work.Asked);
            try
            {
                if (GameWorld.Current == null || !GameWorld.Current.Ready) await ctx.WaitUntil(() => GameWorld.Current?.Ready == true, 60, "the world");
                var args = new McpArgs(work.Args);
                var why = Agents.AgentMode.Check(work.Name, args);
                // (an agent's job is put down for what else it does with its body)
                if (why == null && Agents.AgentFeature.Instance?.Jobs is { Running: true } jobs) await jobs.Before(work.Tool, args);
                result = why != null ? McpToolResult.Error(why) : await work.Tool.Run(ctx, args) ?? McpToolResult.Text("ok");
            }
            catch (McpToolException e) { result = McpToolResult.Error(e.Message); }
            catch (OperationCanceledException) { result = McpToolResult.Error(work.Name + " was cancelled (timeout)"); }
            catch (Exception e)
            {
                GD.PrintErr($"[mcp] tool {work.Name} threw: {e}");
                result = McpToolResult.Error($"{work.Name} failed: {e.GetType().Name}: {e.Message}");
            }
            finally { if (current == work) current = null; }
            if (!work.Name.StartsWith("agent_")) Agents.AgentFeature.Instance?.Jobs?.Attach(result);
            // an agent hears the chat with every answer (not with the gateway's own calls, agent_*)
            if (agents) Agents.AgentFeature.Instance?.Attach(result);
            string first = result.Content.Count > 0 && result.Content[0]["type"]?.GetValue<string>() == "text" ? result.Content[0]["text"]?.GetValue<string>() : "";
            if (first != null && first.Length > 160) first = first[..160] + "...";
            GD.Print($"[mcp] tool {work.Name} {McpJson.Short(work.Args)} -> {(result.IsError ? "error: " + first?.Replace('\n', ' ') : "ok")} ({sw.Elapsed.TotalMilliseconds:0} ms)");
            work.Done.TrySetResult(result);
        }

        public static Task NextFrame()
        {
            var tcs = new TaskCompletionSource<bool>();
            lock (frameLock) frameWaiters.Add(tcs);
            return tcs.Task;
        }
    }

    public sealed partial class McpPump : Node
    {
        public override void _Process(double delta) => McpHost.Pump();
    }

    /// <summary>What a tool works with (main thread): the world, waits, conversions.</summary>
    public sealed class McpCtx
    {
        public readonly CancellationToken Cancel;
        /// <summary>A tool an AI agent called, which hears somebody speak to it meanwhile (AgentFeature.Interrupts).</summary>
        public bool Agents;
        public McpCtx(CancellationToken cancel) { Cancel = cancel; }

        public GameWorld W => GameWorld.Current ?? throw new McpToolException("the world is not ready");
        public Main M => Main.Instance;

        public async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) { Cancel.ThrowIfCancellationRequested(); await McpHost.NextFrame(); }
        }

        public async Task Seconds(double s)
        {
            ulong end = Godot.Time.GetTicksMsec() + (ulong)(s * 1000);
            while (Godot.Time.GetTicksMsec() < end) await Frames(1);
        }

        public async Task WaitUntil(Func<bool> cond, double timeout, string what)
        {
            ulong end = Godot.Time.GetTicksMsec() + (ulong)(timeout * 1000);
            while (true)
            {
                bool ok;
                try { ok = cond(); } catch { ok = false; }
                if (ok) return;
                if (Godot.Time.GetTicksMsec() > end) throw new McpToolException($"timed out after {timeout:0} s waiting for {what}");
                await Frames(1);
            }
        }

        public static JsonArray V3(Vector3 v) => new(Math.Round(v.X, 2), Math.Round(v.Y, 2), Math.Round(v.Z, 2));

        /// <summary>A point argument: [x, z] (ground height) or [x, y, z].</summary>
        public Vector3 Point(McpArgs a, string name)
        {
            var arr = a.Arr(name) ?? throw new McpToolException($"missing '{name}' ([x, z] or [x, y, z])");
            if (arr.Count == 2) { float x = (float)McpArgs.ToNum(arr[0], name), z = (float)McpArgs.ToNum(arr[1], name); return W.Terrain.OnGround(x, z); }
            if (arr.Count == 3) return new Vector3((float)McpArgs.ToNum(arr[0], name), (float)McpArgs.ToNum(arr[1], name), (float)McpArgs.ToNum(arr[2], name));
            throw new McpToolException($"'{name}' must be [x, z] or [x, y, z]");
        }
    }
}
