// Puffy 3D clouds: a few dozen cotton-ball cumulus (flat-bottomed clusters of soft blobs) drifting with the wind high
// above the valley and over the mountains, lit from the sun's side and melting into the sky's haze with distance. The
// sky shader draws the distant cloud layer overhead; these give depth and parallax toward the horizon. They wrap
// around the camera (shrinking away before the far plane); how many there are follows the cloudiness (a cloud only
// comes or goes while out of sight).
// Also the sky_debug MCP tool (GPU timings, sky settings).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    [GameFeature("clouds", 5)]
    public sealed partial class Clouds : Node3D, IGameFeature
    {
        // (the wall of cloud round the world's end is Clouds.Wall.cs)
        const int Count = 36, Variants = 10;
        const float Range = 2700f;                      // the clouds wrap around the camera in a square this wide
        const float FadeFrom = 1080f, FadeTo = 1330f;   // and shrink away before the camera's far plane (1400 m)
        const float MountainLift = 210f;                // how much higher they fly over the mountains
        const float SideLift = 70f;                     // and over the lower ranges on the valley's sides

        sealed class Puff
        {
            public MeshInstance3D Node;
            public float X, Z, Y, Size, Flat, Yaw, Threshold;
            public bool Active = true;   // follows the cloudiness, changed only while out of sight
        }

        GameWorld world;
        ShaderMaterial mat;
        readonly List<Puff> puffs = new();
        Shader gameSkyShader;

        public void Init(GameWorld w)
        {
            world = w;
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/clouds.gdshader") };
            var rng = new Random(5150);
            var meshes = new ArrayMesh[Variants];
            for (int i = 0; i < Variants; i++) meshes[i] = BuildCloud(rng);
            BuildWall(rng);
            // a jittered grid, so they never clump
            int grid = (int)Math.Ceiling(Math.Sqrt(Count));
            float cell = Range / grid;
            for (int i = 0; i < Count; i++)
            {
                var p = new Puff
                {
                    X = -Range / 2 + (i % grid + 0.15f + 0.7f * (float)rng.NextDouble()) * cell,
                    Z = -Range / 2 + (i / grid + 0.15f + 0.7f * (float)rng.NextDouble()) * cell,
                    Y = 165f + (float)rng.NextDouble() * 70f,
                    Size = 65f + (float)rng.NextDouble() * 55f,
                    Flat = 0.75f + (float)rng.NextDouble() * 0.3f,
                    Yaw = (float)rng.NextDouble() * Mathf.Tau,
                    Threshold = 0.28f + 0.3f * (float)rng.NextDouble(),
                };
                p.Node = new MeshInstance3D
                {
                    Name = $"Cloud{i}", Mesh = meshes[i % Variants],
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                };
                AddChild(p.Node);
                puffs.Add(p);
            }
            Place(0);
        }

        /// <summary>One cumulus, in model units: the flat base at y = 0, the top at y = 1, about 2 long (x) and 1 deep.</summary>
        ArrayMesh BuildCloud(Random rng, bool coarse = false)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var blobs = new List<(Vector3 C, Vector3 Rad)>();
            float len = R(1.5f, 2.3f), depth = R(0.8f, 1.15f);
            // the base: a flat-bottomed slab of overlapping, flattened blobs (two rows, tapering toward the ends)
            int nx = Mathf.CeilToInt(len / 0.42f);
            for (int iz = 0; iz < 2; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float u = (float)ix / (nx - 1) - 0.5f, w = iz - 0.5f;
                    float taper = 1f - 4f * u * u * 0.45f;
                    float r = R(0.3f, 0.38f) * taper;
                    var c = new Vector3(u * len * 0.9f + R(-0.05f, 0.05f), r * 0.3f, w * depth * 0.45f * taper + R(-0.06f, 0.06f));
                    blobs.Add((c, new Vector3(r * 1.25f, r * 0.75f, r * 1.1f)));
                }
            // the heads: one to three big domes on top, the biggest near the middle
            int m = rng.Next(1, 4);
            for (int j = 0; j < m; j++)
            {
                float r = R(0.38f, 0.5f) * (j == 0 ? 1.15f : 0.85f);
                float x = (j == 0 ? R(-0.1f, 0.1f) : (j == 1 ? -1f : 1f) * R(0.18f, 0.3f)) * len;
                blobs.Add((new Vector3(x, r * 0.7f + R(0.08f, 0.16f), R(-0.08f, 0.08f) * depth), new Vector3(r * 1.05f, r, r)));
            }
            // shoulders: medium puffs between the heads and the base, on the outside, for a lumpy cauliflower outline
            int k = rng.Next(3, 6);
            for (int j = 0; j < k; j++)
            {
                float r = R(0.2f, 0.28f);
                float x = R(-0.36f, 0.36f) * len;
                float side = j % 2 == 0 ? -1f : 1f;
                blobs.Add((new Vector3(x, R(0.32f, 0.5f), side * R(0.15f, 0.3f) * depth), new Vector3(r * 1.1f, r, r)));
            }
            float top = 0f;
            foreach (var b in blobs) top = Mathf.Max(top, b.C.Y + b.Rad.Y);
            var mb = new MeshBuilder(mat);
            foreach (var b in blobs)
            {
                var c = b.C / top; var rad = b.Rad / top;
                // flat bottoms: cut every blob at the cloud's base
                float cut = c.Y - rad.Y < 0f ? Mathf.Clamp(-c.Y / rad.Y, -0.95f, 0.9f) : -1f;
                // the round heads finest (their outline is what you see), the flat base and the shoulders a little coarser
                int lat = rad.Y > 0.33f ? 12 : rad.X > 0.3f ? 10 : 9, lon = rad.Y > 0.33f ? 22 : rad.X > 0.3f ? 18 : 16;
                // (the wall round the world's end is only ever seen from afar, and there is a lot of it)
                if (coarse) { lat = lat * 3 / 5; lon = lon * 3 / 5; }
                mb.Ellipsoid(c, rad, Colors.White, lat, lon, cut);
            }
            return mb.ToMesh();
        }

        public override void _Process(double delta)
        {
            if (world == null || GetTree().Paused) return;
            Place((float)delta);
        }

        void Place(float dt)
        {
            var time = world.Time;
            var cam = GetViewport().GetCamera3D();
            var c = cam != null ? cam.GlobalPosition : Vector3.Zero;
            foreach (var p in puffs)
            {
                p.X = Wrap(p.X + time.Wind.X * dt);
                p.Z = Wrap(p.Z + time.Wind.Y * dt);
                float rx = Wrap(p.X - c.X), rz = Wrap(p.Z - c.Z);
                float dist = Mathf.Sqrt(rx * rx + rz * rz);
                float s = 1f - Mathf.SmoothStep(FadeFrom, FadeTo, dist);
                if (s <= 0f || dt == 0f) p.Active = time.Cloudiness > p.Threshold;
                bool vis = s > 0.02f && p.Active;
                p.Node.Visible = vis;
                if (!vis) continue;
                float size = p.Size * s;
                // (over the mountains they fly higher, clear of the peaks)
                float cx = c.X + rx, cz = c.Z + rz;
                float lift = MathF.Max(MountainLift * Noise.Smooth(-150f, 150f, WorldLayout.MountainFront(cx) - cz),
                    SideLift * Noise.Smooth(-150f, 150f, WorldLayout.SideInto(cx, cz)));
                p.Node.Transform = new Transform3D(new Basis(Vector3.Up, p.Yaw).Scaled(new Vector3(size, size * p.Flat, size)),
                    new Vector3(c.X + rx, p.Y + lift, c.Z + rz));
            }
            mat.SetShaderParameter("lit_color", time.CloudLit);
            mat.SetShaderParameter("shade_color", time.CloudShade);
            mat.SetShaderParameter("rim_color", time.CloudRim);
            mat.SetShaderParameter("sky_top", time.SkyTop);
            mat.SetShaderParameter("sky_horizon", time.SkyHorizon);
            mat.SetShaderParameter("sky_ground", time.SkyGround);
            mat.SetShaderParameter("glow_color", time.SkyGlow);
            mat.SetShaderParameter("glow_amount", time.SkyGlowAmount);
            mat.SetShaderParameter("sun_dir", time.SunDir);
            mat.SetShaderParameter("light_dir", time.LightDir);
            // (in the storm at the world's end the clouds go into the mist like everything else)
            mat.SetShaderParameter("mist_density", time.MistDensity);
            mat.SetShaderParameter("mist_color", time.MistColor);
        }

        static float Wrap(float v) => v - Range * Mathf.Floor(v / Range + 0.5f);

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("sky_debug", "Sky performance and settings: measures the GPU / CPU render time over some frames (frames), and can " +
                "change the sky's process mode (automatic / quality / incremental / realtime), radiance size (32..2048), the background " +
                "(sky / color), show or hide the 3D clouds, try another sky shader, or make the northern lights play (aurora: " +
                "0..1 every night wherever the camera is, -1 as the night and the place have it).", S.Object(
                ("frames", S.Int("Frames to average the render time over (0: no measurement).", 0, 2000)),
                ("process_mode", S.Str("Sky process mode.", "automatic", "quality", "incremental", "realtime")),
                ("radiance", S.Int("Radiance size.", 32, 2048)),
                ("background", S.Str("Background.", "sky", "color")),
                ("clouds3d", S.Bool("Show the 3D clouds.")),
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
                        ["cloudiness"] = Math.Round(world.Time.Cloudiness, 2),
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
                        await c.Frames(10);
                        double gpu = 0, cpu = 0, gmin = double.MaxValue;
                        ulong t0 = Godot.Time.GetTicksUsec();
                        for (int i = 0; i < frames; i++)
                        {
                            await c.Frames(1);
                            double g = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
                            gpu += g; gmin = Math.Min(gmin, g);
                            cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid);
                        }
                        double wall = (Godot.Time.GetTicksUsec() - t0) / 1000.0 / frames;
                        RenderingServer.ViewportSetMeasureRenderTime(rid, false);
                        o["gpu_ms"] = Math.Round(gpu / frames, 3);
                        o["gpu_min_ms"] = Math.Round(gmin, 3);
                        o["cpu_ms"] = Math.Round(cpu / frames, 3);
                        o["frame_ms"] = Math.Round(wall, 2);
                    }
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
