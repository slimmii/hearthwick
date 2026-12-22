// The settings one can turn one by one on the graphics screen (UI/GraphicsScreen.cs): each reads and sets a part of the
// level's GraphicsPreset (World/Graphics.cs). What is chosen here lies over the level and is kept next to it in
// user://settings.cfg ([graphics], a key each); choosing a level clears it. A new setting is one entry in All: the
// screen's row (under its group's heading), the file and the MCP tool follow from it. One that is only read when the game starts
// (AtStart: it is baked into the meshes, or is the renderer itself) is kept like any other, and Waiting until then; a choice the
// renderer at work cannot do (Idle) may be made, and the screen says it has no effect.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.World
{
    /// <summary>One setting: its key in the file, its name and what it does (English, shown through Loc), its choices, and how
    /// a choice is read from a preset and put into one.</summary>
    public sealed record GraphicsOption(string Key, string Name, string Hint, (string Value, string Name)[] Choices,
        Func<GraphicsPreset, string> Get, Func<GraphicsPreset, string, GraphicsPreset> Set)
    {
        /// <summary>The heading it stands under on the screen (the options of a group follow each other in All).</summary>
        public string Group { get; init; }
        /// <summary>Read only when the game starts.</summary>
        public bool AtStart { get; init; }
        /// <summary>Whether it differs from what this run started with (else: from GraphicsFeature.Started).</summary>
        Func<bool> Differs { get; init; }
        /// <summary>The choices that do nothing with the renderer at work (null: there are none with any).</summary>
        Func<string, bool> Without { get; init; }

        /// <summary>It comes with the next start of the game.</summary>
        public bool Waiting => AtStart && (Differs?.Invoke() ?? Get(GraphicsFeature.Preset) != Get(GraphicsFeature.Started));
        public static bool AnyWaiting => All.Any(o => o.Waiting);
        /// <summary>The renderer at work cannot do this choice.</summary>
        public bool Idle(string value) => Without?.Invoke(value) ?? false;

        static readonly string Picture = Loc.N("Picture"), Shadow = Loc.N("Shadows"), World = Loc.N("World"), Speed = Loc.N("Speed");
        /// <summary>The group that stands with the window's own settings.</summary>
        public static readonly string Window = Loc.N("The window");

        public bool Has(string value) => Choices.Any(c => c.Value == value);

        static readonly (string, string)[] OffOn = { ("off", Loc.N("Off")), ("on", Loc.N("On")) };
        static string Word(bool on) => on ? "on" : "off";

        public static readonly IReadOnlyList<GraphicsOption> All = new[]
        {
            new GraphicsOption("renderer", Loc.N("Renderer"),
                Loc.N("How the picture is made. Mobile is much faster on old graphics, without soft corners and the sharp upscaling."),
                new[] { ("forward", "Forward+"), ("mobile", "Mobile") }, p => p.Mobile ? "mobile" : "forward", (p, v) => p with { Mobile = v == "mobile" })
                { Group = Picture, AtStart = true, Differs = () => Renderer.Waiting, Without = _ => Renderer.OnOpenGl },
            new GraphicsOption("resolution", Loc.N("Resolution"),
                Loc.N("The most the world is drawn in, scaled up to a bigger window. Text and menus are always sharp."),
                new[] { ("540", "540p"), ("720", "720p"), ("1080", "1080p"), ("1440", "1440p"), ("full", Loc.N("Full")) },
                p => p.MaxPixels switch { 960 * 540 => "540", 1280 * 720 => "720", 1920 * 1080 => "1080", 2560 * 1440 => "1440", _ => "full" },
                (p, v) => p with { MaxPixels = v switch { "540" => 960 * 540, "720" => 1280 * 720, "1080" => 1920 * 1080, "1440" => 2560 * 1440, _ => int.MaxValue } })
                { Group = Picture },
            new GraphicsOption("upscale", Loc.N("Scaling up"),
                Loc.N("How a world drawn smaller than the window is made to fit it. Sharp (FSR) brings out the edges and costs a little."),
                new[] { ("soft", Loc.N("Soft")), ("sharp", Loc.N("Sharp")) },
                p => p.Upscale == Viewport.Scaling3DModeEnum.Fsr ? "sharp" : "soft",
                (p, v) => p with { Upscale = v == "sharp" ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear })
                { Group = Picture, Without = v => v == "sharp" && (Renderer.OnMobile || Renderer.OnOpenGl) },
            new GraphicsOption("antialiasing", Loc.N("Smooth edges"),
                Loc.N("FXAA is cheap and a little soft; MSAA is sharper and costs more."),
                new[] { ("off", Loc.N("Off")), ("fxaa", "FXAA"), ("msaa2", "MSAA 2x"), ("msaa4", "MSAA 4x") },
                p => p.Msaa switch { Viewport.Msaa.Disabled => p.ScreenAA == Viewport.ScreenSpaceAAEnum.Fxaa ? "fxaa" : "off", Viewport.Msaa.Msaa2X => "msaa2", _ => "msaa4" },
                (p, v) => p with
                {
                    Msaa = v switch { "msaa2" => Viewport.Msaa.Msaa2X, "msaa4" => Viewport.Msaa.Msaa4X, _ => Viewport.Msaa.Disabled },
                    ScreenAA = v == "fxaa" ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled,
                })
                { Group = Picture, Without = v => v == "fxaa" && Renderer.OnOpenGl },
            new GraphicsOption("ssao", Loc.N("Soft corners"),
                Loc.N("Gentle shade in corners and where things stand on the ground (ambient occlusion)."),
                OffOn, p => Word(p.Ssao), (p, v) => p with { Ssao = v == "on" })
                { Group = Picture, Without = v => v == "on" && Renderer.OnMobile },
            new GraphicsOption("glow", Loc.N("Glow"),
                Loc.N("Light spills a little round lamps, fires and the sun."),
                OffOn, p => Word(p.Glow), (p, v) => p with { Glow = v == "on" })
                { Group = Picture },
            new GraphicsOption("debanding", Loc.N("Smooth sky"),
                Loc.N("No stripes of colour in the sky and the mist."),
                OffOn, p => p.Debanding ? "on" : "off", (p, v) => p with { Debanding = v == "on" })
                { Group = Picture, Without = v => v == "on" && Renderer.OnOpenGl },
            new GraphicsOption("shadows", Loc.N("Shadows"),
                Loc.N("How sharp and soft the sun's shadows are, and how far off they are still drawn."),
                new[] { ("lowest", Loc.N("Lowest")), ("low", Loc.N("Low")), ("medium", Loc.N("Medium")), ("high", Loc.N("High")) },
                p => p.ShadowDistance == GraphicsFeature.Lowest.ShadowDistance ? "lowest" : p.ShadowDistance == GraphicsFeature.Low.ShadowDistance ? "low" : p.ShadowDistance == GraphicsFeature.Medium.ShadowDistance ? "medium" : "high",
                (p, v) =>
                {
                    var from = v switch { "lowest" => GraphicsFeature.Lowest, "low" => GraphicsFeature.Low, "medium" => GraphicsFeature.Medium, _ => GraphicsFeature.High };
                    return p with { ShadowAtlas = from.ShadowAtlas, SoftShadows = from.SoftShadows, ShadowSplits = from.ShadowSplits, ShadowDistance = from.ShadowDistance };
                })
                { Group = Shadow },
            new GraphicsOption("smallshadows", Loc.N("Small shadows"),
                Loc.N("Hedges, bean poles and what stands in and round the houses cast shadows too."),
                OffOn, p => p.SmallShadows ? "on" : "off", (p, v) => p with { SmallShadows = v == "on" })
                { Group = Shadow, AtStart = true },
            new GraphicsOption("water", Loc.N("Water"),
                Loc.N("Detailed: foam round posts, reeds and swimmers, and what is under water shimmers. Simple is faster."),
                new[] { ("simple", Loc.N("Simple")), ("detailed", Loc.N("Detailed")) },
                p => p.DetailedWater ? "detailed" : "simple", (p, v) => p with { DetailedWater = v == "detailed" })
                { Group = World },
            new GraphicsOption("waves", Loc.N("Waves"),
                Loc.N("How finely the waves on the sea and the lakes are shaped. Coarse has a quarter of the triangles."),
                new[] { ("fine", Loc.N("Fine")), ("coarse", Loc.N("Coarse")) }, p => p.CoarseWaves ? "coarse" : "fine", (p, v) => p with { CoarseWaves = v == "coarse" })
                { Group = World, AtStart = true },
            new GraphicsOption("reach", Loc.N("Small things"),
                Loc.N("From how far plants, furniture and other small things are drawn."),
                new[] { ("nearest", Loc.N("Nearest")), ("near", Loc.N("Near")), ("medium", Loc.N("Medium")), ("far", Loc.N("Far")) },
                p => p.Reach == GraphicsFeature.Lowest.Reach ? "nearest" : p.Reach == GraphicsFeature.Low.Reach ? "near" : p.Reach == GraphicsFeature.Medium.Reach ? "medium" : "far",
                (p, v) => p with { Reach = v switch { "nearest" => GraphicsFeature.Lowest.Reach, "near" => GraphicsFeature.Low.Reach, "medium" => GraphicsFeature.Medium.Reach, _ => GraphicsFeature.High.Reach } })
                { Group = World },
            new GraphicsOption("afar", Loc.N("Simple from afar"),
                Loc.N("Sooner: houses, trees, crops, the ground and everything else turn into simpler versions from nearer by, and furniture is not drawn as far."),
                new[] { ("late", Loc.N("Later")), ("soon", Loc.N("Sooner")) }, p => p.SimpleAfar ? "soon" : "late", (p, v) => p with { SimpleAfar = v == "soon" })
                { Group = World, AtStart = true },
            new GraphicsOption("shapes", Loc.N("Shapes"),
                Loc.N("Simple: round things have fewer sides, and hedges, crops and the trees far off fewer faces."),
                new[] { ("round", Loc.N("Round")), ("plain", Loc.N("Simple")) }, p => p.PlainShapes ? "plain" : "round", (p, v) => p with { PlainShapes = v == "plain" })
                { Group = World, AtStart = true },
            new GraphicsOption("surfaces", Loc.N("Surfaces"),
                Loc.N("Detailed: from close by wood, cloth, fur and stone show their grain, and the ground never repeats. Simple is faster."),
                new[] { ("simple", Loc.N("Simple")), ("detailed", Loc.N("Detailed")) }, p => p.PlainSurfaces ? "simple" : "detailed", (p, v) => p with { PlainSurfaces = v == "simple" })
                { Group = World, AtStart = true },
            new GraphicsOption("grass", Loc.N("Grass"),
                Loc.N("How many tufts of grass and clover grow."),
                new[] { ("full", Loc.N("Full")), ("half", Loc.N("Half")) }, p => p.HalfGrass ? "half" : "full", (p, v) => p with { HalfGrass = v == "half" })
                { Group = World, AtStart = true },
            new GraphicsOption("lawn", Loc.N("Lawns"),
                Loc.N("How thick the short grass round you grows."),
                new[] { ("none", Loc.N("Bare")), ("thin", Loc.N("Thin")), ("medium", Loc.N("Medium")), ("full", Loc.N("Full")) },
                p => p.Lawn <= 0f ? "none" : p.Lawn <= GraphicsFeature.Low.Lawn ? "thin" : p.Lawn <= GraphicsFeature.Medium.Lawn ? "medium" : "full",
                (p, v) => p with { Lawn = v switch { "none" => 0f, "thin" => GraphicsFeature.Low.Lawn, "medium" => GraphicsFeature.Medium.Lawn, _ => 1f } })
                { Group = World },
            new GraphicsOption("clouds", Loc.N("Clouds"),
                Loc.N("How finely the clouds are painted. They are painted a little every frame, whatever the window's size."),
                new[] { ("simple", Loc.N("Simple")), ("medium", Loc.N("Medium")), ("fine", Loc.N("Fine")) },
                p => p.Clouds switch { 0 => "simple", 1 => "medium", _ => "fine" }, (p, v) => p with { Clouds = v switch { "simple" => 0, "medium" => 1, _ => 2 } })
                { Group = World },
            new GraphicsOption("weather", Loc.N("Weather"),
                Loc.N("Off: the sky is always fair, with a few clouds. Simple: rain, fog and grey days, with less rain that does not splash."),
                new[] { ("off", Loc.N("Off")), ("simple", Loc.N("Simple")), ("full", Loc.N("Full")) },
                p => p.Weather switch { 0 => "off", 1 => "simple", _ => "full" }, (p, v) => p with { Weather = v switch { "off" => 0, "simple" => 1, _ => 2 } })
                { Group = World },
            new GraphicsOption("framerate", Loc.N("Frames a second"),
                Loc.N("The most that are drawn. Fewer keep a laptop cool, and a cool one does not slow down."),
                new[] { ("30", "30"), ("60", "60"), ("free", Loc.N("No limit")) },
                p => p.MaxFps switch { 30 => "30", 60 => "60", _ => "free" },
                (p, v) => p with { MaxFps = v switch { "30" => 30, "60" => 60, _ => 0 } })
                { Group = Speed },
            new GraphicsOption("pace", Loc.N("Keep the pace"),
                Loc.N("While the graphics card is late, the world is drawn smaller for a while (and simpler, with Simple from afar on Sooner). It aims at the frames a second chosen above, 60 at most."),
                OffOn, p => p.Pace ? "on" : "off", (p, v) => p with { Pace = v == "on" })
                { Group = Speed },
            new GraphicsOption("prepass", Loc.N("Depth first"),
                Loc.N("Finds out what is hidden before anything is coloured. Off is faster where the triangles are what is slow: on old graphics."),
                OffOn, p => p.DepthPrepass ? "on" : "off", (p, v) => p with { DepthPrepass = v == "on" })
                { Group = Speed, Without = v => v == "on" ? Renderer.OnMobile : Renderer.OnOpenGl },
            new GraphicsOption("exclusive", Loc.N("Screen"),
                Loc.N("For the game alone: faster in full screen, but other windows do not show over it."),
                new[] { ("shared", Loc.N("Shared")), ("alone", Loc.N("The game's alone")) }, p => p.Exclusive ? "alone" : "shared", (p, v) => p with { Exclusive = v == "alone" })
                { Group = Window },
        };

        public static GraphicsOption Find(string key) => All.FirstOrDefault(o => o.Key == key);
    }
}
