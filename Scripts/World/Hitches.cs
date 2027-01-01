// Long frames, and what they were spent on. Every frame the watcher (first to run, ProcessPriority int.MinValue) measures
// the time since the last one; a frame longer than the threshold (50 ms, --hitches=ms) is written down with what went on
// in it: its phases on the main thread (the scripts' process step, from this node to its Tail, which processes last; what
// follows it, timers and deferred calls; the renderer's drawing; the physics steps; the process_frame signal, where awaits
// go on), each feature's Tick (GameWorld.TickUs), the renderer's CPU and GPU time, the garbage collector's pauses, the shader pipelines Godot had to compile (draw: a stutter the first time
// something is seen) and how many objects, nodes and how much video memory came or went. The MCP tool `hitches` lists them;
// with --hitches each one is also printed ([hitch] ...), without it those over 150 ms, so a player's log says where it went. Costs a few counters a frame.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    [GameFeature("hitches", 960)]
    public sealed partial class Hitches : Node, IGameFeature
    {
        /// <summary>One long frame.</summary>
        public sealed class Hitch
        {
            public double At, Ms, BusyMs, ScriptsMs, AfterMs, RenderMs, PhysicsMs, SignalsMs, RenderCpuMs, GpuMs, TicksMs, GcPauseMs, AllocMb, VideoMb;
            public int Gc0, Gc1, Gc2, PipeDraw, PipeSurface, PipeMesh, PipeSpec, PipeCanvas, Objects, Nodes, Resources;
            public Vector3 Where;
            public float Under;
            public (string Name, double Ms)[] Top;
        }

        /// <summary>The counters read at the start of a frame; a hitch is the difference between two of them.</summary>
        struct Counters
        {
            public int Gc0, Gc1, Gc2;
            public double GcPauseMs, AllocBytes, PipeDraw, PipeSurface, PipeMesh, PipeSpec, PipeCanvas, Objects, Nodes, Resources, Video;

            public static Counters Read() => new()
            {
                Gc0 = GC.CollectionCount(0), Gc1 = GC.CollectionCount(1), Gc2 = GC.CollectionCount(2),
                GcPauseMs = GC.GetTotalPauseDuration().TotalMilliseconds,
                AllocBytes = GC.GetTotalAllocatedBytes(false),
                PipeDraw = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw),
                PipeSurface = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface),
                PipeMesh = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh),
                PipeSpec = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization),
                PipeCanvas = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas),
                Objects = Performance.GetMonitor(Performance.Monitor.ObjectCount),
                Nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
                Resources = Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
                Video = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed),
            };
        }

        GameWorld world;
        Rid viewport;
        long last;
        // the moments of the frame: physics' first callback, the process_frame signal, this node's _Process (the first),
        // the tail's (the last), the renderer's start and end of drawing
        long physHead, signal, tail, preDraw, postDraw;

        /// <summary>Processes last of all: the end of the scripts' process step.</summary>
        sealed partial class Tail : Node
        {
            public Hitches Of;
            public override void _Process(double delta) => Of.tail = Stopwatch.GetTimestamp();
        }
        Counters before;
        int readyFrames;
        double threshold = 50, printed = -1;
        const double Long = 150;
        bool print;
        readonly List<Hitch> hitches = new();
        const int Keep = 300;
        // a histogram of all frames since the last clear
        long frames, over33, over50, over100, over250;
        double worst, sumMs;
        // what was allocated since the last clear: everywhere, on the main thread, by each feature's Tick; the collections
        long allocFrom, mainFrom; long[] ticksFrom = Array.Empty<long>(); int[] gcFrom = new int[3]; double pauseFrom; long clearedAt;

        void Mark()
        {
            allocFrom = GC.GetTotalAllocatedBytes(false); mainFrom = GC.GetAllocatedBytesForCurrentThread();
            ticksFrom = (long[])world.TickBytes.Clone();
            for (int g = 0; g < 3; g++) gcFrom[g] = GC.CollectionCount(g);
            pauseFrom = GC.GetTotalPauseDuration().TotalMilliseconds;
            clearedAt = Stopwatch.GetTimestamp();
        }

        /// <summary>The garbage made since the last clear, per second: all of it, the main thread's, the features' Ticks' (the
        /// most first), and the collections it took.</summary>
        JsonObject Garbage()
        {
            double secs = Math.Max(0.001, (Stopwatch.GetTimestamp() - clearedAt) / (double)Stopwatch.Frequency);
            double Rate(long bytes) => Math.Round(bytes / 1048576.0 / secs, 2);
            var ticks = world.TickBytes;
            var top = new JsonObject();
            long sum = 0;
            var list = new List<(string, long)>();
            for (int i = 0; i < ticks.Length && i < world.Features.Count; i++)
            {
                long d = ticks[i] - (i < ticksFrom.Length ? ticksFrom[i] : 0);
                sum += d;
                list.Add((world.Features[i].GetType().Name, d));
            }
            foreach (var (name, d) in list.OrderByDescending(x => x.Item2).Take(12)) if (d > 0) top[name] = Rate(d);
            long main = GC.GetAllocatedBytesForCurrentThread() - mainFrom;
            return new JsonObject
            {
                ["seconds"] = Math.Round(secs, 1),
                ["all_mb_s"] = Rate(GC.GetTotalAllocatedBytes(false) - allocFrom),
                ["main_thread_mb_s"] = Rate(main),
                ["ticks_mb_s"] = Rate(sum),
                ["other_main_mb_s"] = Rate(main - sum),
                ["ticks_top_mb_s"] = top,
                ["collections"] = $"{GC.CollectionCount(0) - gcFrom[0]}/{GC.CollectionCount(1) - gcFrom[1]}/{GC.CollectionCount(2) - gcFrom[2]}",
                ["gc_pause_ms"] = Math.Round(GC.GetTotalPauseDuration().TotalMilliseconds - pauseFrom, 1),
                ["heap_mb"] = Math.Round(GC.GetGCMemoryInfo().HeapSizeBytes / 1048576.0),
                ["last_ephemeral"] = Collection(GCKind.Ephemeral),
                ["last_full"] = Collection(GCKind.FullBlocking),
                ["last_background"] = Collection(GCKind.Background),
                ["server"] = System.Runtime.GCSettings.IsServerGC,
                ["latency"] = System.Runtime.GCSettings.LatencyMode.ToString(),
            };
        }

        static JsonObject Collection(GCKind kind)
        {
            var m = GC.GetGCMemoryInfo(kind);
            if (m.Index == 0) return null;
            static double Mb(long b) => Math.Round(b / 1048576.0, 1);
            var gens = new JsonArray();
            for (int g = 0; g < m.GenerationInfo.Length; g++)
            {
                var gi = m.GenerationInfo[g];
                gens.Add(new JsonObject { ["before_mb"] = Mb(gi.SizeBeforeBytes), ["after_mb"] = Mb(gi.SizeAfterBytes), ["frag_after_mb"] = Mb(gi.FragmentationAfterBytes) });
            }
            return new JsonObject
            {
                ["index"] = m.Index, ["generation"] = m.Generation, ["compacted"] = m.Compacted, ["concurrent"] = m.Concurrent,
                ["pause_ms"] = Math.Round(m.PauseDurations[0].TotalMilliseconds + (m.PauseDurations.Length > 1 ? m.PauseDurations[1].TotalMilliseconds : 0), 2),
                ["promoted_mb"] = Mb(m.PromotedBytes), ["pinned"] = m.PinnedObjectsCount, ["finalizing"] = m.FinalizationPendingCount,
                ["heap_mb"] = Mb(m.HeapSizeBytes), ["committed_mb"] = Mb(m.TotalCommittedBytes), ["fragmented_mb"] = Mb(m.FragmentedBytes),
                ["generations"] = gens,
            };
        }

        public void Init(GameWorld w)
        {
            world = w;
            ProcessPriority = int.MinValue;
            ProcessPhysicsPriority = int.MinValue;
            AddChild(new Tail { Of = this, ProcessPriority = int.MaxValue, Name = "Tail" });
            w.GetTree().ProcessFrame += OnSignal;
            RenderingServer.FramePreDraw += OnPreDraw;
            RenderingServer.FramePostDraw += OnPostDraw;
            viewport = w.GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            print = Args.Has("hitches");
            threshold = Args.GetFloat("hitches", 50);
            if (threshold < 5) threshold = 50;
            before = Counters.Read();
            last = Stopwatch.GetTimestamp();
        }

        void OnSignal() => signal = Stopwatch.GetTimestamp();
        void OnPreDraw() => preDraw = Stopwatch.GetTimestamp();
        void OnPostDraw() => postDraw = Stopwatch.GetTimestamp();

        public override void _ExitTree()
        {
            GetTree().ProcessFrame -= OnSignal;
            RenderingServer.FramePreDraw -= OnPreDraw;
            RenderingServer.FramePostDraw -= OnPostDraw;
        }

        long lastPhys;
        public override void _PhysicsProcess(double delta)
        {
            // (the first physics step of this frame: no _Process since the last one)
            long now = Stopwatch.GetTimestamp();
            if (lastPhys <= last) physHead = now;
            lastPhys = now;
        }

        // the main thread's own CPU time (Linux: clock_gettime of the thread's clock): a long frame the thread spent little of
        // on the CPU was waiting (for the graphics card, a lock, or other programs on a busy machine), not working
        double cpuWas = -1;
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct TimeSpec { public long Sec, Nsec; }
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")]
        static extern int ClockGetTime(int clock, out TimeSpec t);
        static bool noClock = !OperatingSystem.IsLinux();
        static double ThreadCpuMs()
        {
            if (noClock) return -1;
            try { return ClockGetTime(3, out var t) == 0 ? t.Sec * 1000.0 + t.Nsec / 1e6 : -1; }   // (3: CLOCK_THREAD_CPUTIME_ID)
            catch (Exception) { noClock = true; return -1; }
        }

        static double Ms(long a, long b) => b > a ? Math.Round((b - a) * 1000.0 / Stopwatch.Frequency, 1) : 0;

        public override void _Process(double delta)
        {
            long now = Stopwatch.GetTimestamp();
            double ms = (now - last) * 1000.0 / Stopwatch.Frequency;
            long head = last;
            double cpu = ThreadCpuMs(), busy = cpuWas >= 0 && cpu >= 0 ? cpu - cpuWas : -1;
            cpuWas = cpu;
            last = now;
            // (the frame that just ended: from the last head to this one)
            bool phys = physHead > head;
            phases = (Ms(head, tail), Ms(tail, preDraw), Ms(preDraw, postDraw), phys ? Ms(physHead, signal) : 0, Ms(phys ? signal : postDraw, now));
            var c = Counters.Read();
            // (the first frames after the world is ready settle what the loading screen left: not counted)
            if (world == null || !world.Ready || world.Mode == GameMode.Title) { readyFrames = 0; before = c; return; }
            if (readyFrames == 0) Mark();
            if (++readyFrames < 30) { before = c; return; }
            frames++; sumMs += ms;
            if (ms > 33.4) over33++;
            if (ms > 50) over50++;
            if (ms > 100) over100++;
            if (ms > 250) over250++;
            worst = Math.Max(worst, ms);
            if (ms >= threshold) Write(ms, busy, c);
            before = c;
        }

        (double Scripts, double After, double Render, double Physics, double Signals) phases;

        void Write(double ms, double busy, Counters c)
        {
            var ticks = world.TickUs;
            var top = new List<(string, double)>();
            double sum = 0;
            for (int i = 0; i < ticks.Length && i < world.Features.Count; i++)
            {
                double t = ticks[i] / 1000.0;
                sum += t;
                if (t >= 1) top.Add((world.Features[i].GetType().Name, Math.Round(t, 1)));
            }
            var h = new Hitch
            {
                At = Math.Round(Time.GetTicksMsec() / 1000.0, 2),
                Ms = Math.Round(ms, 1), BusyMs = Math.Round(busy, 1),
                ScriptsMs = phases.Scripts, AfterMs = phases.After, RenderMs = phases.Render, PhysicsMs = phases.Physics, SignalsMs = phases.Signals,
                RenderCpuMs = Math.Round(RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport), 1),
                GpuMs = Math.Round(RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport), 1),
                TicksMs = Math.Round(sum, 1),
                GcPauseMs = Math.Round(c.GcPauseMs - before.GcPauseMs, 1),
                AllocMb = Math.Round((c.AllocBytes - before.AllocBytes) / 1048576.0, 1),
                Gc0 = c.Gc0 - before.Gc0, Gc1 = c.Gc1 - before.Gc1, Gc2 = c.Gc2 - before.Gc2,
                PipeDraw = (int)(c.PipeDraw - before.PipeDraw), PipeSurface = (int)(c.PipeSurface - before.PipeSurface),
                PipeMesh = (int)(c.PipeMesh - before.PipeMesh), PipeSpec = (int)(c.PipeSpec - before.PipeSpec),
                PipeCanvas = (int)(c.PipeCanvas - before.PipeCanvas),
                Objects = (int)(c.Objects - before.Objects), Nodes = (int)(c.Nodes - before.Nodes),
                Resources = (int)(c.Resources - before.Resources),
                VideoMb = Math.Round((c.Video - before.Video) / 1048576.0, 1),
                Where = world.Player?.GlobalPosition ?? Vector3.Zero,
                Under = world.Time?.Submerged ?? 0f,
                Top = top.OrderByDescending(t => t.Item2).Take(6).ToArray(),
            };
            hitches.Add(h);
            if (hitches.Count > Keep) hitches.RemoveAt(0);
            // (a really long one always, one a second at most: so the log of whoever's game it was says what it was)
            if (!print && (ms < Long || h.At - printed < 1.0)) return;
            printed = h.At;
            GD.Print("[hitch] " + Line(h));
        }

        static string Line(Hitch h)
        {
            var s = $"{h.Ms} ms{(h.BusyMs >= 0 ? $" ({h.BusyMs} on the CPU)" : "")} at {h.At}s ({h.Where.X:0},{h.Where.Z:0}{(h.Under > 0 ? ", under water" : "")}): scripts {h.ScriptsMs} (ticks {h.TicksMs}), after {h.AfterMs}, render {h.RenderMs} (cpu {h.RenderCpuMs}, gpu {h.GpuMs}), physics {h.PhysicsMs}, signals {h.SignalsMs}";
            if (h.GcPauseMs > 0.5 || h.Gc2 > 0) s += $", gc {h.GcPauseMs} ms ({h.Gc0}/{h.Gc1}/{h.Gc2})";
            if (h.AllocMb >= 1) s += $", alloc {h.AllocMb} MB";
            int pipes = h.PipeDraw + h.PipeSurface + h.PipeMesh + h.PipeCanvas;
            if (pipes > 0) s += $", pipelines draw {h.PipeDraw} surface {h.PipeSurface} mesh {h.PipeMesh} canvas {h.PipeCanvas}";
            if (h.Nodes != 0 || h.Objects != 0) s += $", objects {h.Objects:+0;-0} nodes {h.Nodes:+0;-0}";
            if (Math.Abs(h.VideoMb) >= 1) s += $", video {h.VideoMb:+0.0;-0.0} MB";
            if (h.Top.Length > 0) s += "; " + string.Join(", ", h.Top.Select(t => $"{t.Name} {t.Ms}"));
            return s;
        }

        JsonObject Report(int n)
        {
            var list = new JsonArray();
            foreach (var h in hitches.OrderByDescending(h => h.Ms).Take(n).OrderBy(h => h.At))
            {
                var top = new JsonObject();
                foreach (var (name, t) in h.Top) top[name] = t;
                list.Add(new JsonObject
                {
                    ["at_s"] = h.At, ["ms"] = h.Ms, ["on_cpu_ms"] = h.BusyMs, ["x"] = Math.Round(h.Where.X), ["z"] = Math.Round(h.Where.Z), ["under_water"] = h.Under > 0,
                    ["scripts_ms"] = h.ScriptsMs, ["ticks_ms"] = h.TicksMs, ["after_scripts_ms"] = h.AfterMs, ["render_ms"] = h.RenderMs,
                    ["physics_ms"] = h.PhysicsMs, ["signals_ms"] = h.SignalsMs,
                    ["render_cpu_ms"] = h.RenderCpuMs, ["gpu_ms"] = h.GpuMs,
                    ["gc_pause_ms"] = h.GcPauseMs, ["gc"] = $"{h.Gc0}/{h.Gc1}/{h.Gc2}", ["alloc_mb"] = h.AllocMb,
                    ["pipelines"] = new JsonObject { ["draw"] = h.PipeDraw, ["surface"] = h.PipeSurface, ["mesh"] = h.PipeMesh, ["specialization"] = h.PipeSpec, ["canvas"] = h.PipeCanvas },
                    ["objects"] = h.Objects, ["nodes"] = h.Nodes, ["resources"] = h.Resources, ["video_mb"] = h.VideoMb,
                    ["ticks"] = top,
                    ["line"] = Line(h),
                });
            }
            return new JsonObject
            {
                ["threshold_ms"] = threshold,
                ["frames"] = frames, ["mean_ms"] = frames > 0 ? Math.Round(sumMs / frames, 2) : 0, ["worst_ms"] = Math.Round(worst, 1),
                ["over_33ms"] = over33, ["over_50ms"] = over50, ["over_100ms"] = over100, ["over_250ms"] = over250,
                ["recorded"] = hitches.Count,
                ["garbage"] = Garbage(),
                ["hitches"] = list,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("hitches", "Long frames since the start (or the last clear) and what each was spent on: the features' Ticks, the " +
                "scripts' process step, physics, the renderer's CPU time, GC pauses, shader pipelines compiled (draw: a stutter the first " +
                "time something is seen), objects and nodes made. A histogram of all frames too. clear=true starts over; threshold=ms " +
                "changes what counts as long (default 50); worst=n lists the n longest (default 20), in the order they happened.",
                S.Object(("clear", S.Bool("Forget what was recorded, after reporting it.")), ("threshold", S.Num("What counts as a long frame, ms.", 5)),
                    ("worst", S.Int("How many of the longest to list (default 20).", 1, Keep))),
                (c, a) =>
                {
                    var res = Report(a.Int("worst", 20));
                    if (a.Has("threshold")) threshold = Math.Max(5, a.Num("threshold", 50));
                    if (a.Bool("clear", false)) { hitches.Clear(); frames = over33 = over50 = over100 = over250 = 0; worst = sumMs = 0; Mark(); }
                    return System.Threading.Tasks.Task.FromResult(McpToolResult.Json(res));
                });
        }
    }
}
