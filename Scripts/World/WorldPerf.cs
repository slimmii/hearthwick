// An MCP tool for tuning the world's dressing (no gameplay): this window's frame rate, its own GPU and CPU render time
// (measured on the viewport, so other programs sharing the GPU distort it less than the fps), draw calls, objects and
// primitives of the last frame; vsync off for the real headroom; and hiding / showing the world's nodes by name prefix to
// see what each kind of thing costs.
using System;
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
        GameWorld world;
        Rid viewport;
        double gpuAvg, cpuAvg;
        // averages over a window of frames (requested by the tool)
        int sampleLeft;
        double sumDc, sumObj, sumPrim, sumGpu;
        int sampled;

        public void Init(GameWorld w)
        {
            world = w;
            viewport = w.GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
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

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("world_perf", "Rendering numbers for tuning the world: fps, this viewport's GPU and CPU render time (ms, smoothed), draw " +
                "calls, objects and primitives in the last frame. vsync=false uncaps the frame rate; hide=\"prefix\" hides every node of the " +
                "world's features whose name starts with it (e.g. \"grass\", \"tree\", \"props_\", \"decor_\"), show=\"prefix\" brings them back.",
                S.Object(("vsync", S.Bool("Vertical sync on (default) or off.")), ("hide", S.Str("Hide nodes with this name prefix.")), ("show", S.Str("Show them again."))),
                async (c, a) =>
                {
                    if (a.Has("vsync")) DisplayServer.WindowSetVsyncMode(a.Bool("vsync", true) ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
                    int touched = 0;
                    foreach (var (prefix, vis) in new[] { (a.Str("hide"), false), (a.Str("show"), true) })
                    {
                        if (string.IsNullOrEmpty(prefix)) continue;
                        foreach (var f in world.Features)
                            if (f is Node n)
                                foreach (var ch in n.GetChildren())
                                    if (ch is Node3D n3 && ch.Name.ToString().StartsWith(prefix)) { n3.Visible = vis; touched++; }
                    }
                    await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
                    sumDc = sumObj = sumPrim = sumGpu = 0; sampled = 0; sampleLeft = 40;
                    while (sampleLeft > 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    int cnt = Math.Max(1, sampled);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["fps"] = Engine.GetFramesPerSecond(),
                        ["gpu_ms"] = Math.Round(sumGpu / cnt, 2),
                        ["cpu_ms"] = Math.Round(cpuAvg, 2),
                        ["draw_calls"] = Math.Round(sumDc / cnt),
                        ["objects"] = Math.Round(sumObj / cnt),
                        ["primitives"] = Math.Round(sumPrim / cnt),
                        ["creases_ms"] = Math.Round(Hearthwick.Art.Occlusion.Spent.Ms), ["versions_ms"] = Math.Round(Hearthwick.Art.PlainMeshes.Ms), ["versions"] = Hearthwick.Art.PlainMeshes.Given, ["creases_vertices"] = Hearthwick.Art.Occlusion.Spent.Vertices,
                        ["nodes_touched"] = touched,
                    });
                });
        }
    }
}
