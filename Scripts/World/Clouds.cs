// The clouds: the dome of them in the sky (Skies/CloudDome.cs) and the wall of cloud round the world's end
// (Clouds.Wall.cs, Shaders/clouds.gdshader, lit with the same light). Also the sky_debug MCP tool (GPU timings, sky
// settings).
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    [GameFeature("clouds", 5)]
    public sealed partial class Clouds : Node3D, IGameFeature
    {
        GameWorld world;
        ShaderMaterial mat;
        Skies.CloudDome dome;
        Shader gameSkyShader;
        double clock = -1;
        bool dressed;

        public void Init(GameWorld w)
        {
            world = w;
            // (without a screen there is nobody to see them)
            if (DisplayServer.GetName() == "headless") { SetProcess(false); return; }
            // (after the water, RenderPriority -2, before everything else that is see-through)
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/clouds.gdshader"), RenderPriority = -1 };
            BuildWall();
            dome = new Skies.CloudDome { Name = "CloudDome" };
            AddChild(dome);
            world.Time.Dome = dome;
            GraphicsFeature.Changed += dome.Resize;
            Light();
        }

        public override void _ExitTree()
        {
            if (dome == null) return;
            GraphicsFeature.Changed -= dome.Resize;
            if (world?.Time is { } t && IsInstanceValid(t) && t.Dome == dome) t.Dome = null;
        }

        public override void _Process(double delta)
        {
            if (world == null) return;
            var time = world.Time;
            // (a leap of the clock: somebody slept, or a tool set it)
            double now = time.Day * 24.0 + time.Hour;
            if (clock >= 0 && Math.Abs(now - clock) > 0.15) dome.Redraw();
            clock = now;
            var w = time.Weather;
            if (Math.Abs(w.Cover - dome.Cover) > 0.2f) dome.Redraw();
            dome.Cover = w.Cover; dome.Deck = w.Deck; dome.Heavy = Math.Max(w.Rain * 0.6f, w.Thunder);
            dome.Wisps = 0.65f * (1f - time.Grey);
            if (dome.Paint(delta, time.Drift, time.LightDir)) time.PushSkyNow();
            if (GetTree().Paused) return;
            // (from under the water the sky is out of sight: Diving/DivingFeature.cs)
            if (dome.Map != null && !dressed)
            {
                dressed = true;
                mat.SetShaderParameter(Names.Of("map_tex"), dome.Map);
                mat.SetShaderParameter(Names.Of("shape_tex"), dome.Shape);
                mat.SetShaderParameter(Names.Of("detail_tex"), dome.Detail);
            }
            wall.Visible = dressed && time.Submerged <= 0f;
            Light();
        }

        void Light()
        {
            var time = world.Time;
            mat.SetShaderParameter(Names.Of("lit_color"), time.CloudLit);
            mat.SetShaderParameter(Names.Of("shade_color"), time.CloudShade);
            mat.SetShaderParameter(Names.Of("rim_color"), time.CloudRim);
            mat.SetShaderParameter(Names.Of("sky_top"), time.SkyTop);
            mat.SetShaderParameter(Names.Of("sky_horizon"), time.SkyHorizon);
            mat.SetShaderParameter(Names.Of("sky_ground"), time.SkyGround);
            mat.SetShaderParameter(Names.Of("glow_color"), time.SkyGlow);
            mat.SetShaderParameter(Names.Of("glow_amount"), time.SkyGlowAmount);
            mat.SetShaderParameter(Names.Of("sun_dir"), time.SunDir);
            mat.SetShaderParameter(Names.Of("light_dir"), time.LightDir);
            mat.SetShaderParameter(Names.Of("flash"), new Vector4(time.FlashDir.X, time.FlashDir.Y, time.FlashDir.Z, time.Flash));
            // (in the storm at the world's end the clouds go into the mist like everything else)
            mat.SetShaderParameter(Names.Of("drift"), time.Drift);
            mat.SetShaderParameter(Names.Of("steps"), dome.Fine.Steps > 40 ? 20 : 10);
            mat.SetShaderParameter(Names.Of("light_steps"), dome.Fine.Steps > 40 ? 3 : 2);
            mat.SetShaderParameter(Names.Of("mist_density"), time.MistDensity);
            mat.SetShaderParameter(Names.Of("mist_color"), time.MistColor);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("sky_debug", "Sky performance and settings: measures the GPU / CPU render time over some frames (frames), and can " +
                "change the sky's process mode (automatic / quality / incremental / realtime), radiance size (32..2048), the background " +
                "(sky / color), show or hide the wall of cloud, try another sky or cloud shader, or make the northern lights play (aurora: " +
                "0..1 every night wherever the camera is, -1 as the night and the place have it).", S.Object(
                ("frames", S.Int("Frames to average the render time over (0: no measurement).", 0, 2000)),
                ("process_mode", S.Str("Sky process mode.", "automatic", "quality", "incremental", "realtime")),
                ("radiance", S.Int("Radiance size.", 32, 2048)),
                ("background", S.Str("Background.", "sky", "color")),
                ("clouds3d", S.Bool("Show the wall of cloud round the world's end.")),
                ("dome_file", S.Str("A shader file to paint the clouds with instead (absolute path; empty restores the game's).")),
                ("wall_file", S.Str("A shader file for the wall of cloud instead (absolute path; empty restores the game's).")),
                ("aurora", S.Num("The northern lights' strength, forced (0..1), or -1 to let the night decide.", -1, 1)),
                ("shader_file", S.Str("A sky shader file to try instead (absolute path; empty restores the game's)."))), async (c, a) =>
                {
                    var env = world.Time.Env.Environment;
                    var sky = env.Sky;
                    if (a.Has("shader_file") && sky.SkyMaterial is ShaderMaterial sm)
                    {
                        gameSkyShader ??= sm.Shader;
                        string f = a.Str("shader_file");
                        sm.Shader = string.IsNullOrEmpty(f) ? gameSkyShader : new Shader { Code = System.IO.File.ReadAllText(f) };
                    }
                    if (a.Has("dome_file") && dome != null)
                        dome.Try(string.IsNullOrEmpty(a.Str("dome_file")) ? null : new Shader { Code = System.IO.File.ReadAllText(a.Str("dome_file")) });
                    if (a.Has("wall_file") && mat != null)
                        mat.Shader = string.IsNullOrEmpty(a.Str("wall_file")) ? GD.Load<Shader>("res://Shaders/clouds.gdshader") : new Shader { Code = System.IO.File.ReadAllText(a.Str("wall_file")) };
                    if (a.Has("process_mode"))
                        sky.ProcessMode = a.Str("process_mode") switch
                        {
                            "quality" => Sky.ProcessModeEnum.Quality,
                            "incremental" => Sky.ProcessModeEnum.Incremental,
                            "realtime" => Sky.ProcessModeEnum.Realtime,
                            _ => Sky.ProcessModeEnum.Automatic,
                        };
                    if (a.Has("radiance"))
                        sky.RadianceSize = a.Int("radiance", 64) switch
                        {
                            <= 32 => Sky.RadianceSizeEnum.Size32,
                            <= 64 => Sky.RadianceSizeEnum.Size64,
                            <= 128 => Sky.RadianceSizeEnum.Size128,
                            <= 256 => Sky.RadianceSizeEnum.Size256,
                            <= 512 => Sky.RadianceSizeEnum.Size512,
                            <= 1024 => Sky.RadianceSizeEnum.Size1024,
                            _ => Sky.RadianceSizeEnum.Size2048,
                        };
                    if (a.Has("background"))
                        env.BackgroundMode = a.Str("background") == "color" ? Godot.Environment.BGMode.Color : Godot.Environment.BGMode.Sky;
                    if (a.Has("clouds3d")) Visible = a.Bool("clouds3d", true);
                    if (a.Has("aurora")) world.Time.AuroraForce = (float)a.Num("aurora", -1);
                    var o = new JsonObject
                    {
                        ["process_mode"] = sky.ProcessMode.ToString(), ["radiance"] = sky.RadianceSize.ToString(),
                        ["background"] = env.BackgroundMode.ToString(), ["clouds3d"] = Visible,
                        ["cloudiness"] = Math.Round(world.Time.Weather.Cover, 2),
                        // (the lights in the sky now; what the clock has for this hour wherever one stands; forced)
                        ["aurora"] = Math.Round(world.Time.Aurora, 2),
                        ["aurora_tonight"] = Math.Round(WorldLayout.NorthernLights(world.Time.Day, world.Time.Hour), 2),
                        ["aurora_forced"] = world.Time.AuroraForce >= 0f,
                    };
                    int frames = a.Int("frames", 0);
                    if (frames > 0)
                    {
                        var rid = GetViewport().GetViewportRid();
                        RenderingServer.ViewportSetMeasureRenderTime(rid, true);
                        dome?.Measure(true);
                        await c.Frames(10);
                        double gpu = 0, cpu = 0, gmin = double.MaxValue, paint = 0;
                        ulong t0 = Godot.Time.GetTicksUsec();
                        for (int i = 0; i < frames; i++)
                        {
                            await c.Frames(1);
                            double g = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
                            gpu += g; gmin = Math.Min(gmin, g);
                            paint += dome?.Measured ?? 0;
                            cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid);
                        }
                        double wall = (Godot.Time.GetTicksUsec() - t0) / 1000.0 / frames;
                        RenderingServer.ViewportSetMeasureRenderTime(rid, false);
                        dome?.Measure(false);
                        o["gpu_ms"] = Math.Round(gpu / frames, 3);
                        o["clouds_ms"] = Math.Round(paint / frames, 3);
                        o["gpu_min_ms"] = Math.Round(gmin, 3);
                        o["cpu_ms"] = Math.Round(cpu / frames, 3);
                        o["frame_ms"] = Math.Round(wall, 2);
                    }
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
