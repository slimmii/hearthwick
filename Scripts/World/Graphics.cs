// How much the graphics card is asked to do: Lowest, Low, Medium or High, or Auto (Low on integrated graphics and on the
// OpenGL fallback, Lowest on Intel's of 2012 to 2016, High on a graphics card of its own). Chosen on the graphics screen (UI/GraphicsScreen.cs, from the pause menu and
// the title screen) and kept in user://settings.cfg (as the language is); --graphics=lowest|low|medium|high|auto sets it for one
// run without keeping it, and without the player's own choices. Those (GraphicsOptions.cs) lie over the level one by one.
// High is the game as it was drawn before there was a choice. A level sets:
//  - how many pixels the world is drawn in at most (RenderScale reads Level.MaxPixels) and how it is scaled up;
//  - anti-aliasing (MSAA, or the cheaper FXAA), ambient occlusion and glow;
//  - the sun's shadows: the atlas, how soft and how far. Every level keeps High's four splits: with two, the shadows of
//    small things blinked on and off from frame to frame on a Mac (Low and Medium, 2026-12-16). Only Lowest has one, over
//    a short distance;
//  - whether the water reads the screen and the depth behind it (DetailedWater: Terrain.DetailedWater);
//  - whether the world's depth is drawn before its colours (DepthPrepass: it saves colouring what is hidden, and costs every
//    triangle twice), how many frames a second are drawn at most (MaxFps, 0: as many as it can), whether the picture gets
//    simpler by itself while the card is late (Pace, World/Pace.cs), whether a full screen is the game's alone (Exclusive);
//  - which of Godot's renderers draws (Mobile, World/Renderer.cs) and how plain the world is made (PlainShapes, SimpleAfar:
//    Art/PlainMeshes.cs; HalfGrass, SmallShadows, CoarseWaves). These are read when the game starts, and what is made goes by
//    Started, not by Preset: a change comes with the next start (GraphicsOption.AtStart).
//    Only Lowest has them otherwise than High: there the triangles are what is slow, and a laptop that draws all it can
//    gets hot and slows down to half. Each is a row of its own on the screen, so any of them can be had at any level;
//  - how thick the short grass round the camera grows (Lawn: World/Lawn.cs; 0: none), and whether wood, cloth, fur and the
//    ground show their grain (PlainSurfaces: Art/Mat.cs, Surface);
//  - how far small things are drawn (Reach): every visibility range in the world that ends within ReachUpTo metres is
//    brought in by it, a far stand-in starts that much sooner (so it still takes over where the near one stops), and
//    what is seen from farther (landmarks, the far trees) stays as it was. Nodes made later are caught as they enter
//    the tree, and the ranges a node was given are kept in its meta, so changing the level back restores them.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    public enum GraphicsLevel { Auto, Lowest, Low, Medium, High }

    /// <summary>What one level asks of the graphics card.</summary>
    public sealed record GraphicsPreset(
        string Name, int MaxPixels, Viewport.Scaling3DModeEnum Upscale, Viewport.Msaa Msaa, Viewport.ScreenSpaceAAEnum ScreenAA,
        bool Ssao, bool Glow, bool Debanding, int ShadowAtlas, RenderingServer.ShadowQuality SoftShadows,
        DirectionalLight3D.ShadowMode ShadowSplits, float ShadowDistance, float Reach, bool DetailedWater,
        bool DepthPrepass = true, int MaxFps = 0, bool Pace = false, bool Exclusive = false,
        bool Mobile = false, bool PlainShapes = false, bool SimpleAfar = false, bool HalfGrass = false, bool SmallShadows = true, bool CoarseWaves = false,
        float Lawn = 1f, bool PlainSurfaces = false, int Clouds = 2, int Weather = 2);

    [GameFeature("graphics", 955)]
    public sealed partial class GraphicsFeature : Node, IGameFeature
    {
        const string File = "user://settings.cfg";
        /// <summary>Ranges ending farther than this are left alone: landmarks and the far stand-ins of trees.</summary>
        const float ReachUpTo = 500f;
        const string RangeMeta = "hw_range", KeepMeta = "hw_range_kept";
        /// <summary>This node's visibility range is not a level's to bring in: whoever made it sees to it (the far ground's blocks).</summary>
        public static void Keep(GeometryInstance3D g) => g.SetMeta(KeepMeta, true);

        /// <summary>For graphics of 2012 to 2016 without a card of their own (an Iris Pro 5200): 30 frames a second, all the time.</summary>
        public static readonly GraphicsPreset Lowest = new("lowest", 960 * 540, Viewport.Scaling3DModeEnum.Bilinear, Viewport.Msaa.Disabled,
            Viewport.ScreenSpaceAAEnum.Fxaa, Ssao: false, Glow: false, Debanding: false, ShadowAtlas: 2048, RenderingServer.ShadowQuality.Hard,
            DirectionalLight3D.ShadowMode.Orthogonal, ShadowDistance: 40f, Reach: 0.4f, DetailedWater: false, DepthPrepass: false, MaxFps: 30,
            Pace: true, Exclusive: true, Mobile: true, PlainShapes: true, SimpleAfar: true, HalfGrass: true, SmallShadows: false, CoarseWaves: true, Lawn: 0f, PlainSurfaces: true, Clouds: 0, Weather: 1);
        public static readonly GraphicsPreset Low = new("low", 1280 * 720, Viewport.Scaling3DModeEnum.Bilinear, Viewport.Msaa.Disabled,
            Viewport.ScreenSpaceAAEnum.Fxaa, Ssao: false, Glow: false, Debanding: false, ShadowAtlas: 2048, RenderingServer.ShadowQuality.Hard,
            DirectionalLight3D.ShadowMode.Parallel4Splits, ShadowDistance: 60f, Reach: 0.55f, DetailedWater: false, Lawn: 0.4f, PlainSurfaces: true, Clouds: 0, Weather: 1);
        public static readonly GraphicsPreset Medium = new("medium", 1920 * 1080, Viewport.Scaling3DModeEnum.Fsr, Viewport.Msaa.Disabled,
            Viewport.ScreenSpaceAAEnum.Fxaa, Ssao: true, Glow: true, Debanding: true, ShadowAtlas: 4096, RenderingServer.ShadowQuality.SoftVeryLow,
            DirectionalLight3D.ShadowMode.Parallel4Splits, ShadowDistance: 85f, Reach: 0.8f, DetailedWater: true, Lawn: 0.7f, Clouds: 1);
        public static readonly GraphicsPreset High = new("high", 2560 * 1440, Viewport.Scaling3DModeEnum.Bilinear, Viewport.Msaa.Msaa2X,
            Viewport.ScreenSpaceAAEnum.Disabled, Ssao: true, Glow: true, Debanding: true, ShadowAtlas: 4096, RenderingServer.ShadowQuality.SoftLow,
            DirectionalLight3D.ShadowMode.Parallel4Splits, ShadowDistance: 110f, Reach: 1f, DetailedWater: true);

        /// <summary>The level chosen (Auto included).</summary>
        public static GraphicsLevel Chosen { get; private set; } = Load();
        /// <summary>What Auto comes to on this machine.</summary>
        public static GraphicsLevel AutoLevel => DetectLevel();
        /// <summary>The level in force.</summary>
        public static GraphicsLevel Level => Chosen == GraphicsLevel.Auto ? AutoLevel : Chosen;
        /// <summary>The level in force as it comes, without the player's own choices.</summary>
        static GraphicsPreset Plain => Level switch { GraphicsLevel.Lowest => Lowest, GraphicsLevel.Low => Low, GraphicsLevel.Medium => Medium, _ => High };
        static GraphicsPreset preset;
        /// <summary>What is in force: the level with the player's own choices over it.</summary>
        public static GraphicsPreset Preset
        {
            get
            {
                if (preset != null) return preset;
                var p = Plain;
                foreach (var o in GraphicsOption.All) if (Own.TryGetValue(o.Key, out var v)) p = o.Set(p, v);
                return preset = p;
            }
        }

        /// <summary>What was in force when the game started, for what is read only then: the renderer and all that is baked into
        /// meshes. (Nothing is drawn without a screen, so there every mesh is the whole one, unless --graphics asks for a level: to check its meshes. It stands below the presets and
        /// Chosen: static fields are set from top to bottom.)</summary>
        public static readonly GraphicsPreset Started = DisplayServer.GetName() == "headless" && !Args.Has("graphics") ? High : Preset;

        static Dictionary<string, string> own;
        /// <summary>The settings the player chose apart from the level, by key.</summary>
        static Dictionary<string, string> Own => own ??= LoadOwn();
        public static bool IsOwn(GraphicsOption o) => Own.ContainsKey(o.Key);
        public static bool AnyOwn => Own.Count > 0;

        public static GraphicsFeature Instance { get; private set; }
        public static event Action Changed;

        GameWorld world;
        readonly Queue<Node> fresh = new();
        bool headless;

        static GraphicsLevel Parse(string s) => s?.ToLowerInvariant() switch
        {
            "lowest" => GraphicsLevel.Lowest, "low" => GraphicsLevel.Low, "medium" => GraphicsLevel.Medium, "high" => GraphicsLevel.High, _ => GraphicsLevel.Auto,
        };

        static GraphicsLevel Load()
        {
            if (Args.Has("graphics")) return Parse(Args.Get("graphics"));
            var cfg = new ConfigFile();
            return cfg.Load(File) == Error.Ok ? Parse((string)cfg.GetValue("graphics", "level", "auto")) : GraphicsLevel.Auto;
        }

        static Dictionary<string, string> LoadOwn()
        {
            var d = new Dictionary<string, string>();
            var cfg = new ConfigFile();
            if (Args.Has("graphics") || cfg.Load(File) != Error.Ok) return d;
            foreach (var o in GraphicsOption.All)
            {
                string v = (string)cfg.GetValue("graphics", o.Key, "");
                if (o.Has(v)) d[o.Key] = v;
            }
            return d;
        }

        static GraphicsLevel? detected;
        static GraphicsLevel DetectLevel()
        {
            if (detected is { } d) return d;
            // no RenderingDevice: the OpenGL (Compatibility) renderer, which Godot falls back to without Vulkan
            if (RenderingServer.GetRenderingDevice() == null) detected = GraphicsLevel.Low;
            else detected = RenderingServer.GetVideoAdapterType() switch
            {
                RenderingDevice.DeviceType.DiscreteGpu => GraphicsLevel.High,
                RenderingDevice.DeviceType.Other => GraphicsLevel.Medium,
                _ => OldIntel(RenderingServer.GetVideoAdapterName()) ? GraphicsLevel.Lowest : GraphicsLevel.Low,   // integrated, virtual, a CPU
            };
            GD.Print($"[graphics] {RenderingServer.GetVideoAdapterName()} ({RenderingServer.GetVideoAdapterType()}): auto is {detected}");
            return detected.Value;
        }

        /// <summary>Intel's graphics of the 3rd to the 5th generation of Core (and the Atoms of then), as Mesa names them: "Intel(R)
        /// Iris(R) Pro Graphics P5200 (HSW GT3)". Newer ones (and Apple's, integrated as well) manage Low.</summary>
        static bool OldIntel(string adapter) => adapter.Contains("Intel") && new[] { "(IVB", "(HSW", "(BYT", "(BDW", "(CHV", "(BSW" }.Any(adapter.Contains);

        /// <summary>Chooses a level, keeps it in the settings (the settings changed one by one go back to it) and applies it.</summary>
        public static void Choose(GraphicsLevel level)
        {
            Chosen = level;
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("graphics", "level", level.ToString().ToLowerInvariant());
            foreach (var o in GraphicsOption.All) if (cfg.HasSectionKey("graphics", o.Key)) cfg.EraseSectionKey("graphics", o.Key);
            cfg.Save(File);
            Own.Clear();
            InForce();
        }

        /// <summary>Sets one setting over the level, keeps it and applies it (what the level has anyway is no longer an own choice).</summary>
        public static void Set(GraphicsOption o, string value)
        {
            if (!o.Has(value)) return;
            var cfg = new ConfigFile();
            cfg.Load(File);
            if (o.Get(Plain) == value)
            {
                Own.Remove(o.Key);
                if (cfg.HasSectionKey("graphics", o.Key)) cfg.EraseSectionKey("graphics", o.Key);
            }
            else { Own[o.Key] = value; cfg.SetValue("graphics", o.Key, value); }
            cfg.Save(File);
            InForce();
        }

        static void InForce()
        {
            bool alone = Preset.Exclusive;   // (as it was: the preset is made anew below)
            preset = null;
            Renderer.Keep();
            if (Preset.Exclusive != alone && Fullscreen) ShowFullscreen(true);
            Instance?.Apply();
            Changed?.Invoke();
        }

        // ---- the window (kept in [window]; what was never chosen is left as the project and the command line have it)

        public static bool Fullscreen => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        public static bool VSync => DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled;

        public static void SetFullscreen(bool on) { Keep("fullscreen", on); ShowFullscreen(on); Changed?.Invoke(); }
        public static void SetVSync(bool on) { Keep("vsync", on); SyncFrames(on); Changed?.Invoke(); }

        // (exclusive, the screen is the game's alone: a desktop that puts windows together on the graphics card takes a sixth of an
        // old one's time for it)
        static void ShowFullscreen(bool on) => DisplayServer.WindowSetMode(!on ? DisplayServer.WindowMode.Windowed
            : Preset.Exclusive ? DisplayServer.WindowMode.ExclusiveFullscreen : DisplayServer.WindowMode.Fullscreen);
        static void SyncFrames(bool on) => DisplayServer.WindowSetVsyncMode(on ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

        static void Keep(string key, bool on)
        {
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("window", key, on);
            cfg.Save(File);
        }

        static bool windowDone;
        /// <summary>The window as it was chosen, once at the start (a new game makes the features again). A run for a level of
        /// its own (--graphics) keeps the window it was given.</summary>
        static void WindowAtStart()
        {
            if (windowDone) return;
            windowDone = true;
            var cfg = new ConfigFile();
            if (Args.Has("graphics") || cfg.Load(File) != Error.Ok) return;
            if (cfg.HasSectionKey("window", "fullscreen") && (bool)cfg.GetValue("window", "fullscreen") != Fullscreen) ShowFullscreen(!Fullscreen);
            if (cfg.HasSectionKey("window", "vsync") && (bool)cfg.GetValue("window", "vsync") != VSync) SyncFrames(!VSync);
        }

        static string LevelName(GraphicsLevel l) => Loc.T(l switch { GraphicsLevel.Lowest => "Lowest", GraphicsLevel.Low => "Low", GraphicsLevel.Medium => "Medium", GraphicsLevel.High => "High", _ => "Auto" });

        /// <summary>A level as the screen names it, e.g. "Auto (Low)".</summary>
        public static string LevelText(GraphicsLevel l) => l == GraphicsLevel.Auto ? Loc.F("Auto ({0})", LevelName(AutoLevel)) : LevelName(l);

        public void Init(GameWorld w)
        {
            world = w;
            Instance = this;
            headless = DisplayServer.GetName() == "headless";
            ProcessMode = ProcessModeEnum.Always;
            if (headless) return;
            GetTree().NodeAdded += OnNodeAdded;
            WindowAtStart();
            // after every feature has made its nodes
            w.AfterStart(Apply);
        }

        public override void _ExitTree()
        {
            if (Instance == this) Instance = null;
            if (!headless) GetTree().NodeAdded -= OnNodeAdded;
        }

        void OnNodeAdded(Node n) { if (n is GeometryInstance3D) fresh.Enqueue(n); }

        public override void _Process(double delta)
        {
            Art.PlainMeshes.Apply(1.5);
            // (a frame late: what is made sets its ranges before or just after it is added)
            if (fresh.Count == 0) return;
            float reach = Preset.Reach;
            while (fresh.Count > 0)
            {
                var n = fresh.Dequeue();
                if (IsInstanceValid(n) && n is GeometryInstance3D g && g.IsInsideTree()) Reach(g, reach);
            }
        }

        /// <summary>Applies the level in force to the window, the environment, the sun and every visibility range.</summary>
        public void Apply()
        {
            if (headless || world == null || !IsInstanceValid(world)) return;
            var p = Preset;
            var vp = world.GetViewport();
            vp.Msaa3D = p.Msaa;
            vp.ScreenSpaceAA = p.ScreenAA;
            vp.UseDebanding = p.Debanding;
            vp.Scaling3DMode = p.Upscale;
            world.Feature<RenderScale>()?.Apply();
            if (world.Time?.Env?.Environment is { } env)
            {
                env.SsaoEnabled = p.Ssao;
                env.GlowEnabled = p.Glow;
            }
            // half-size ambient occlusion at medium quality is Godot's default; low quality on Medium
            RenderingServer.EnvironmentSetSsaoQuality(Level == GraphicsLevel.High ? RenderingServer.EnvironmentSsaoQuality.Medium : RenderingServer.EnvironmentSsaoQuality.Low,
                true, 0.5f, 2, 50f, 300f);
            RenderingServer.DirectionalShadowAtlasSetSize(p.ShadowAtlas, true);
            RenderingServer.DirectionalSoftShadowFilterSetQuality(p.SoftShadows);
            RenderingServer.PositionalSoftShadowFilterSetQuality(p.SoftShadows);
            if (world.Time?.Sun is { } sun)
            {
                sun.DirectionalShadowMode = p.ShadowSplits;
                sun.DirectionalShadowMaxDistance = p.ShadowDistance;
            }
            if (world.Terrain != null) { world.Terrain.DetailedWater = p.DetailedWater; world.Terrain.Reach = p.Reach; }
            DepthFirst(p.DepthPrepass);
            Art.PlainMeshes.SetThreshold(vp);
            if ((p.MaxFps > 0 ? p.MaxFps : startFps) is var fps && Engine.MaxFps != fps) Engine.MaxFps = fps;
            int n = ReachAll(world, p.Reach);
            GD.Print($"[graphics] {Chosen} -> {p.Name}: {n} visibility ranges at {p.Reach * 100f:0}%");
        }

        /// <summary>The most frames a second the game was started with (--max-fps; 0: no limit).</summary>
        static readonly int startFps = Engine.MaxFps;

        const string PrepassSetting = "rendering/driver/depth_prepass/enable";
        /// <summary>The depth drawn before the colours or not. (A project setting, but the renderer reads it every frame. It is left
        /// alone until a level wants it otherwise.)</summary>
        static void DepthFirst(bool on)
        {
            if ((bool)ProjectSettings.GetSetting(PrepassSetting, true) != on) ProjectSettings.SetSetting(PrepassSetting, on);
        }

        static int ReachAll(Node root, float reach)
        {
            int n = 0;
            var stack = new Stack<Node>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                if (node is GeometryInstance3D g && Reach(g, reach)) n++;
                foreach (var c in node.GetChildren()) stack.Push(c);
            }
            return n;
        }

        /// <summary>Brings in the visibility range of a node made while one plays, as the level does with all of them.</summary>
        public static void BringIn(GeometryInstance3D g) => Reach(g, Preset.Reach);

        /// <summary>Brings a node's visibility range in by reach (1: as it was made). False when it has none to change.</summary>
        static bool Reach(GeometryInstance3D g, float reach)
        {
            float b = g.VisibilityRangeBegin, e = g.VisibilityRangeEnd, bm = g.VisibilityRangeBeginMargin, em = g.VisibilityRangeEndMargin;
            float[] o = g.HasMeta(RangeMeta) ? g.GetMeta(RangeMeta).AsFloat32Array() : null;
            // the ranges it was made with: the kept ones, unless its code has set new ones since they were last brought in
            if (o == null || o.Length != 5 || !Same(o, o[4], b, e, bm, em)) o = new[] { b, e, bm, em, 1f };
            bool near = o[0] <= 0f && o[1] > 0f && o[1] <= ReachUpTo;   // a near range: its end comes in
            bool far = o[0] > 0f && o[0] <= ReachUpTo;                   // a far stand-in: its start comes in
            if (!near && !far || g.HasMeta(KeepMeta)) return false;
            o[4] = reach;
            Scaled(o, reach, out b, out e, out bm, out em);
            g.VisibilityRangeBegin = b; g.VisibilityRangeEnd = e;
            g.VisibilityRangeBeginMargin = bm; g.VisibilityRangeEndMargin = em;
            g.SetMeta(RangeMeta, o);
            return true;
        }

        static void Scaled(float[] o, float reach, out float b, out float e, out float bm, out float em)
        {
            bool near = o[0] <= 0f && o[1] <= ReachUpTo;
            b = o[0] * reach; bm = o[2] * reach;
            e = near ? o[1] * reach : o[1]; em = near ? o[3] * reach : o[3];
        }

        static bool Same(float[] o, float reach, float b, float e, float bm, float em)
        {
            Scaled(o, reach, out float b2, out float e2, out float bm2, out float em2);
            return Mathf.IsEqualApprox(b, b2) && Mathf.IsEqualApprox(e, e2) && Mathf.IsEqualApprox(bm, bm2) && Mathf.IsEqualApprox(em, em2);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("graphics", "The graphics level (the pause menu's Graphics screen): auto, lowest, low, medium or high, and the settings one by one over it " +
                "(option and value; options lists them with what is in force, own those that differ from the level, waiting those that come with the next start of the game, no_effect those whose value the renderer at work cannot do). Without them it only reports: the chosen level, what auto comes to on this machine, the graphics card and the settings in force. " +
                "census=true adds the triangles in range of the camera by kind of node (the heaviest first), to find what to draw less of.",
                S.Object(("level", S.Str("The level to choose (kept in the settings).", "auto", "lowest", "low", "medium", "high")),
                    ("option", S.Str("One setting to change, kept (renderer and how the world is made, " + string.Join(", ", GraphicsOption.All.Where(o => o.AtStart).Select(o => o.Key)) + ", only at the next start).", GraphicsOption.All.Select(o => o.Key).ToArray())),
                    ("value", S.Str("What to set the option to (a wrong one answers with the choices).")),
                    ("census", S.Bool("Also count the triangles in range by kind of node.")),
                    ("memory", S.Bool("Also what the meshes take of the card's memory, by kind of node.")),
                    ("try_atlas", S.Num("Trial, not kept: the sun's shadow atlas size.")),
                    ("try_distance", S.Num("Trial, not kept: the sun's shadow distance.")),
                    ("try_splits", S.Num("Trial, not kept: 1, 2 or 4 shadow splits.")),
                    ("try_soft", S.Num("Trial, not kept: the soft shadow quality, 0 (hard) to 5.")),
                    ("try_angle", S.Num("Trial, not kept: how wide the sun is, in degrees (its shadows' edges blur with the distance).")),
                    ("try_blur", S.Num("Trial, not kept: the blur of the shadows' edges."))), async (c, a) =>
                {
                    if (a.Has("level")) Choose(Parse(a.Str("level")));
                    if (a.Has("option"))
                    {
                        var opt = GraphicsOption.Find(a.Str("option"));
                        if (opt == null) return McpToolResult.Error("no such option: " + string.Join(", ", GraphicsOption.All.Select(x => x.Key)));
                        if (!opt.Has(a.Str("value", ""))) return McpToolResult.Error($"{opt.Key} is one of: " + string.Join(", ", opt.Choices.Select(x => x.Value)));
                        Set(opt, a.Str("value"));
                    }
                    if (a.OptNum("try_atlas") is double ta) RenderingServer.DirectionalShadowAtlasSetSize((int)ta, true);
                    if (a.OptNum("try_soft") is double ts) RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)(int)ts);
                    if (world.Time?.Sun is { } tsun)
                    {
                        if (a.OptNum("try_distance") is double td) tsun.DirectionalShadowMaxDistance = (float)td;
                        if (a.OptNum("try_angle") is double tg) tsun.LightAngularDistance = (float)tg;
                        if (a.OptNum("try_blur") is double tb) tsun.ShadowBlur = (float)tb;
                        if (a.OptNum("try_splits") is double tp) tsun.DirectionalShadowMode = tp >= 4 ? DirectionalLight3D.ShadowMode.Parallel4Splits
                            : tp >= 2 ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Orthogonal;
                    }
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    var p = Preset;
                    var win = GetTree().Root;
                    static JsonArray Keys(Func<GraphicsOption, bool> which) => new(GraphicsOption.All.Where(which).Select(x => (JsonNode)x.Key).ToArray());
                    var o = new JsonObject
                    {
                        ["chosen"] = Chosen.ToString().ToLowerInvariant(),
                        ["auto"] = AutoLevel.ToString().ToLowerInvariant(),
                        ["level"] = p.Name,
                        ["adapter"] = RenderingServer.GetVideoAdapterName(),
                        ["adapter_type"] = RenderingServer.GetVideoAdapterType().ToString(),
                        ["renderer"] = RenderingServer.GetRenderingDevice() == null ? "opengl3" : "vulkan",
                        ["rendering_method"] = RenderingServer.GetCurrentRenderingMethod(), ["restart_wanted"] = GraphicsOption.AnyWaiting,
                        ["waiting"] = Keys(x => x.Waiting), ["no_effect"] = Keys(x => x.Idle(x.Get(p))),
                        ["window"] = $"{win.Size.X} x {win.Size.Y}",
                        ["render_scale"] = MathF.Round(win.Scaling3DScale * 100f) / 100f,
                        ["max_pixels"] = p.MaxPixels,
                        ["msaa"] = p.Msaa.ToString(), ["fxaa"] = p.ScreenAA == Viewport.ScreenSpaceAAEnum.Fxaa,
                        ["ssao"] = p.Ssao, ["glow"] = p.Glow,
                        ["shadow_atlas"] = p.ShadowAtlas, ["soft_shadows"] = p.SoftShadows.ToString(),
                        ["shadow_splits"] = p.ShadowSplits.ToString(), ["shadow_distance"] = p.ShadowDistance,
                        ["reach"] = p.Reach,
                        ["upscale"] = p.Upscale.ToString(), ["debanding"] = p.Debanding,
                        ["depth_prepass"] = p.DepthPrepass, ["max_fps"] = Engine.MaxFps, ["pace_step"] = Pace.Step,
                        ["options"] = new JsonObject(GraphicsOption.All.Select(x => KeyValuePair.Create(x.Key, (JsonNode)x.Get(p)))),
                        ["own"] = new JsonArray(Own.Keys.Select(k => (JsonNode)k).ToArray()),
                        ["fullscreen"] = Fullscreen, ["vsync"] = VSync,
                    };
                    if (world.Time?.Sun is { } ssun)
                        o["sun"] = new JsonObject { ["splits"] = ssun.DirectionalShadowMode.ToString(), ["distance"] = ssun.DirectionalShadowMaxDistance,
                            ["shadows"] = ssun.ShadowEnabled, ["opacity"] = ssun.ShadowOpacity };
                    if (a.Bool("census", false)) o["census"] = Census();
                    if (a.Bool("memory", false)) o["memory"] = MeshMemory.Census(world, Kind);
                    return McpToolResult.Json(o);
                });
        }

        /// <summary>The triangles of every visible mesh within its visibility range of the camera, summed by kind (the node's
        /// name without its numbers, under its parent's), the heaviest 40 first; a MultiMesh counts all its instances, and near meshes whose far stand-in shows do not count.</summary>
        JsonArray Census()
        {
            var cam = GetViewport().GetCamera3D();
            var at = cam?.GlobalPosition ?? Vector3.Zero;
            var sums = new Dictionary<string, (long Tris, int Nodes)>();
            var stack = new Stack<Node>();
            stack.Push(world);
            var tris = new Dictionary<Mesh, long>();
            long Tris(Mesh m)
            {
                if (m == null) return 0;
                if (tris.TryGetValue(m, out long t)) return t;
                for (int s = 0; s < m.GetSurfaceCount(); s++)
                {
                    var arr = m.SurfaceGetArrays(s);
                    var idx = arr[(int)Mesh.ArrayType.Index];
                    t += idx.VariantType != Variant.Type.Nil && idx.AsInt32Array().Length > 0 ? idx.AsInt32Array().Length / 3 : arr[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length / 3;
                }
                return tris[m] = t;
            }
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                foreach (var ch in n.GetChildren()) stack.Push(ch);
                if (n is not GeometryInstance3D g || !g.IsVisibleInTree()) continue;
                float d = (g.GlobalTransform * g.GetAabb().GetCenter()).DistanceTo(at);   // (as Godot measures the range)
                if (g.VisibilityRangeEnd > 0f && d > g.VisibilityRangeEnd) continue;
                if (d < g.VisibilityRangeBegin) continue;
                // (the near meshes of something whose far stand-in is in its range: hidden)
                if (!g.VisibilityParent.IsEmpty && g.GetNodeOrNull(g.VisibilityParent) is GeometryInstance3D vp && vp.IsVisibleInTree()
                    && (vp.GlobalTransform * vp.GetAabb().GetCenter()).DistanceTo(at) >= vp.VisibilityRangeBegin) continue;
                long t = g switch
                {
                    MeshInstance3D mi => Tris(mi.Mesh),
                    MultiMeshInstance3D mm when mm.Multimesh != null => Tris(mm.Multimesh.Mesh) * (mm.Multimesh.VisibleInstanceCount >= 0 ? mm.Multimesh.VisibleInstanceCount : mm.Multimesh.InstanceCount),
                    _ => 0,
                };
                if (t == 0) continue;
                string key = Kind(n.GetParent()?.Name ?? "") + "/" + Kind(n.Name);
                sums.TryGetValue(key, out var v);
                sums[key] = (v.Tris + t, v.Nodes + 1);
            }
            var list = new List<KeyValuePair<string, (long Tris, int Nodes)>>(sums);
            list.Sort((x, y) => y.Value.Tris.CompareTo(x.Value.Tris));
            var res = new JsonArray();
            for (int i = 0; i < Math.Min(40, list.Count); i++)
                res.Add(new JsonObject { ["kind"] = list[i].Key, ["triangles"] = list[i].Value.Tris, ["nodes"] = list[i].Value.Nodes });
            return res;
        }

        static string Kind(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in name) if (!char.IsDigit(ch) && ch != '-' && ch != '@') sb.Append(ch);
            return sb.ToString().TrimEnd('_');
        }
    }
}
