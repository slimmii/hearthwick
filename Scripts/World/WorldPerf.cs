// An MCP tool for tuning the world (no gameplay): this window's frame rate, its own GPU and CPU render time (measured on
// the viewport, so other programs sharing the GPU distort it less than the fps), draw calls, objects and primitives;
// vsync off for the real headroom; and hiding / showing the world's nodes by name prefix to see what each kind of thing
// costs. Over a window of frames it also measures where the main thread's time goes (tools/perf_bench.py, docs/perf-plan.md):
//   frame times (mean, percentiles): from one SceneTree.ProcessFrame to the next;
//   the phases of a frame: process (ProcessFrame to RenderingServer.FramePreDraw: every node's _Process), draw
//   (FramePreDraw to FramePostDraw: the render thread's submission), rest (FramePostDraw to the next physics step or
//   frame: vsync, input, the frame pacing) and physics (PhysicsFrame to ProcessFrame);
//   each feature's Tick (Core/TickTimes.cs), what the managed code allocates, the collections, and the slow frames.
// The phase hooks and the tick timing are on only while a window is sampled. WorldPerf.Tools.cs has the switches and
// counts that go with it (perf_set, perf_census, perf_tris).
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
    [GameFeature("world_perf", 950)]
    public sealed partial class WorldPerf : Node, IGameFeature
    {
        /// <summary>A frame longer than this is listed with its phases.</summary>
        const double SlowMs = 20;
        const int DefaultFrames = 40, MaxFrames = 5000;

        GameWorld world;
        Rid viewport;
        double gpuAvg, cpuAvg;
        // averages over a window of frames (requested by the tool)
        int sampleLeft;
        double sumDc, sumObj, sumPrim, sumGpu;
        int sampled;

        // the phases (see the top): what the current frame has had so far, and the sums over the window
        enum Phase { Process, Draw, Rest, Physics }
        readonly double[] phaseNow = new double[4], phaseSum = new double[4];
        int phaseFrames;
        long lastMark;
        Phase? lastPhase;
        long frameStart;
        readonly List<double> frameMs = new();
        readonly int[] gcAtFrame = new int[3];
        readonly List<JsonObject> slow = new();
        Action onProcess, onPhysics, onPreDraw, onPostDraw;

        public void Init(GameWorld w)
        {
            world = w;
            viewport = w.GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            onProcess = () => Mark(Phase.Process);
            onPhysics = () => Mark(Phase.Physics);
            onPreDraw = () => Mark(Phase.Draw);
            onPostDraw = () => Mark(Phase.Rest);
        }

        public void Tick(double dt)
        {
            gpuAvg += (RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport) - gpuAvg) * 0.1;
            cpuAvg += (RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport) - cpuAvg) * 0.1;
            if (sampleLeft > 0)
            {
                sampleLeft--;
                sumDc += Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
                sumObj += Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
                sumPrim += Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
                sumGpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
                sampled++;
            }
        }

        static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        /// <summary>A phase begins: the time since the last mark belonged to the one before. A new frame begins with Process.</summary>
        void Mark(Phase p)
        {
            long now = Stopwatch.GetTimestamp();
            if (lastPhase is Phase last) phaseNow[(int)last] += Ms(now - lastMark);
            if (p == Phase.Process)
            {
                if (frameStart != 0) EndFrame(Ms(now - frameStart));
                frameStart = now;
            }
            lastMark = now; lastPhase = p;
        }

        void EndFrame(double ms)
        {
            frameMs.Add(ms);
            phaseFrames++;
            for (int i = 0; i < 4; i++) phaseSum[i] += phaseNow[i];
            int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            if (ms > SlowMs)
                slow.Add(new JsonObject
                {
                    ["ms"] = Math.Round(ms, 1),
                    ["process"] = Math.Round(phaseNow[0], 1), ["draw"] = Math.Round(phaseNow[1], 1),
                    ["rest"] = Math.Round(phaseNow[2], 1), ["physics"] = Math.Round(phaseNow[3], 1),
                    ["gc"] = $"{g0 - gcAtFrame[0]}/{g1 - gcAtFrame[1]}/{g2 - gcAtFrame[2]}",
                    ["at_s"] = Math.Round(Time.GetTicksMsec() / 1000.0, 2),
                });
            gcAtFrame[0] = g0; gcAtFrame[1] = g1; gcAtFrame[2] = g2;
            Array.Clear(phaseNow);
        }

        void Hooks(bool on)
        {
            var tree = GetTree();
            if (on)
            {
                tree.ProcessFrame += onProcess; tree.PhysicsFrame += onPhysics;
                RenderingServer.FramePreDraw += onPreDraw; RenderingServer.FramePostDraw += onPostDraw;
            }
            else
            {
                tree.ProcessFrame -= onProcess; tree.PhysicsFrame -= onPhysics;
                RenderingServer.FramePreDraw -= onPreDraw; RenderingServer.FramePostDraw -= onPostDraw;
            }
        }

        /// <summary>Hides or shows the world's nodes whose name starts with prefix: the world's own children (the terrain,
        /// a whole feature by its class name) and their children. Returns how many it touched.</summary>
        int SetVisible(string prefix, bool vis)
        {
            int touched = 0;
            foreach (var top in world.GetChildren())
            {
                if (top.Name.ToString().StartsWith(prefix))
                {
                    if (top is Node3D t3) { t3.Visible = vis; touched++; continue; }
                    foreach (var ch in top.GetChildren())
                        if (ch is Node3D c3) { c3.Visible = vis; touched++; }
                    continue;
                }
                foreach (var ch in top.GetChildren())
                    if (ch is Node3D n3 && ch.Name.ToString().StartsWith(prefix)) { n3.Visible = vis; touched++; }
            }
            return touched;
        }

        static double Pct(List<double> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * q))];

        /// <summary>Counts the scene's nodes: visible geometry and lights (with and without shadows).</summary>
        void CountScene(out int geometry, out int lights, out int shadowLights)
        {
            geometry = lights = shadowLights = 0;
            var stack = new Stack<Node>();
            stack.Push(GetTree().Root);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                if (n is Node3D n3 && !n3.Visible) continue;
                if (n is GeometryInstance3D) geometry++;
                else if (n is Light3D l) { lights++; if (l.ShadowEnabled) shadowLights++; }
                for (int i = n.GetChildCount() - 1; i >= 0; i--) stack.Push(n.GetChild(i));
            }
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("world_perf", "Rendering numbers for tuning the world: fps, this viewport's GPU and CPU render time (ms), draw calls, " +
                "objects and primitives, averaged over `frames` frames. Also where the main thread's time goes over them: frame times " +
                "(mean, p50, p95, p99, max), the phases of a frame (process: every node's _Process; draw: the render submission; rest: " +
                "vsync and pacing; physics), each feature's Tick (ms per frame and the longest), KB allocated per frame, garbage " +
                "collections, the frames over 20 ms with their phases, and node, visible geometry and light counts. vsync=false " +
                "uncaps the frame rate; hide=\"prefix\" hides every node of the world whose name starts with it (a child of the world " +
                "such as \"Terrain\" or a feature's class name such as \"Vegetation\", or a feature's child such as \"grass\", \"props_\"), " +
                "show=\"prefix\" brings them back.",
                S.Object(("vsync", S.Bool("Vertical sync on (default) or off.")), ("hide", S.Str("Hide nodes with this name prefix.")),
                    ("show", S.Str("Show them again.")), ("frames", S.Int($"How many frames to average over (default {DefaultFrames}).", 1, MaxFrames))),
                async (c, a) =>
                {
                    if (a.Has("vsync")) DisplayServer.WindowSetVsyncMode(a.Bool("vsync", true) ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
                    int touched = 0;
                    if (a.Str("hide") is { Length: > 0 } hide) touched += SetVisible(hide, false);
                    if (a.Str("show") is { Length: > 0 } show) touched += SetVisible(show, true);
                    await ToSignal(GetTree().CreateTimer(0.5, true, false, true), SceneTreeTimer.SignalName.Timeout);

                    int frames = Math.Clamp(a.Int("frames", DefaultFrames), 1, MaxFrames);
                    sumDc = sumObj = sumPrim = sumGpu = 0; sampled = 0;
                    frameMs.Clear(); slow.Clear(); Array.Clear(phaseNow); Array.Clear(phaseSum); phaseFrames = 0;
                    frameStart = 0; lastPhase = null;
                    for (int i = 0; i < 3; i++) gcAtFrame[i] = GC.CollectionCount(i);
                    int gc0 = gcAtFrame[0], gc1 = gcAtFrame[1], gc2 = gcAtFrame[2];
                    // the window starts with the next frame, so every hook and the tick timing see whole frames
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    Hooks(true);
                    TickTimes.Start();
                    long alloc0 = GC.GetTotalAllocatedBytes();
                    sampleLeft = frames;
                    try { while (sampleLeft > 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
                    finally { Hooks(false); TickTimes.Stop(); sampleLeft = 0; }
                    long allocated = GC.GetTotalAllocatedBytes() - alloc0;

                    int cnt = Math.Max(1, sampled), pf = Math.Max(1, phaseFrames);
                    var sorted = frameMs.OrderBy(x => x).ToList();
                    var ids = FeatureCatalog.All.ToDictionary(e => e.Type, e => e.Id);
                    var ticks = new JsonObject();
                    var tickMax = new JsonObject();
                    double tickTotal = 0;
                    var report = TickTimes.Report();
                    foreach (var (key, mean, _) in report)
                    {
                        string id = key as string ?? (ids.TryGetValue(key.GetType(), out var fid) ? fid : key.GetType().Name);
                        tickTotal += mean;
                        if (mean >= 0.005) ticks[id] = Math.Round(mean, 3);
                    }
                    foreach (var (key, _, max) in report.OrderByDescending(x => x.Max))
                        if (max >= 0.3) tickMax[key as string ?? (ids.TryGetValue(key.GetType(), out var fid) ? fid : key.GetType().Name)] = Math.Round(max, 2);
                    CountScene(out int geometry, out int lights, out int shadowLights);
                    var slowArr = new JsonArray();
                    foreach (var s in slow) slowArr.Add(s);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["fps"] = Engine.GetFramesPerSecond(),
                        ["gpu_ms"] = Math.Round(sumGpu / cnt, 2),
                        ["cpu_ms"] = Math.Round(cpuAvg, 2),
                        ["draw_calls"] = Math.Round(sumDc / cnt),
                        ["objects"] = Math.Round(sumObj / cnt),
                        ["primitives"] = Math.Round(sumPrim / cnt),
                        ["nodes_touched"] = touched,
                        ["frames"] = frameMs.Count,
                        ["frame_ms"] = Math.Round(frameMs.Count > 0 ? frameMs.Average() : 0, 2),
                        ["p50_ms"] = Math.Round(Pct(sorted, 0.50), 2),
                        ["p95_ms"] = Math.Round(Pct(sorted, 0.95), 2),
                        ["p99_ms"] = Math.Round(Pct(sorted, 0.99), 2),
                        ["max_ms"] = Math.Round(sorted.Count > 0 ? sorted[^1] : 0, 2),
                        ["phases_ms"] = new JsonObject
                        {
                            ["process"] = Math.Round(phaseSum[0] / pf, 2), ["draw"] = Math.Round(phaseSum[1] / pf, 2),
                            ["rest"] = Math.Round(phaseSum[2] / pf, 2), ["physics"] = Math.Round(phaseSum[3] / pf, 2),
                        },
                        ["ticks_ms"] = Math.Round(tickTotal, 3),
                        ["ticks"] = ticks,
                        ["tick_max_ms"] = tickMax,
                        ["alloc_kb_per_frame"] = Math.Round(allocated / 1024.0 / Math.Max(1, TickTimes.Frames), 1),
                        ["gc"] = new JsonObject
                        {
                            ["gen0"] = GC.CollectionCount(0) - gc0, ["gen1"] = GC.CollectionCount(1) - gc1, ["gen2"] = GC.CollectionCount(2) - gc2,
                        },
                        ["slow_frames"] = slowArr,
                        ["nodes"] = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
                        ["geometry_visible"] = geometry,
                        ["lights"] = lights,
                        ["lights_shadowed"] = shadowLights,
                        ["managed_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0),
                        ["vram_mb"] = Math.Round(Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0),
                    });
                });
            RegisterTools(r);
        }
    }
}
