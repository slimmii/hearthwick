// The settings one can turn one by one on the graphics screen (UI/GraphicsScreen.cs): each reads and sets a part of the
// level's GraphicsPreset (World/Graphics.cs). What is chosen here lies over the level and is kept next to it in
// user://settings.cfg ([graphics], a key each); choosing a level clears it. A new setting is one entry in All: the
// screen's row, the file and the MCP tool follow from it.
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
        public bool Has(string value) => Choices.Any(c => c.Value == value);

        static readonly (string, string)[] OffOn = { ("off", Loc.N("Off")), ("on", Loc.N("On")) };
        static string Word(bool on) => on ? "on" : "off";

        public static readonly IReadOnlyList<GraphicsOption> All = new[]
        {
            new GraphicsOption("resolution", Loc.N("Resolution"),
                Loc.N("The most the world is drawn in, scaled up to a bigger window. Text and menus are always sharp."),
                new[] { ("540", "540p"), ("720", "720p"), ("1080", "1080p"), ("1440", "1440p"), ("full", Loc.N("Full")) },
                p => p.MaxPixels switch { 960 * 540 => "540", 1280 * 720 => "720", 1920 * 1080 => "1080", 2560 * 1440 => "1440", _ => "full" },
                (p, v) => p with { MaxPixels = v switch { "540" => 960 * 540, "720" => 1280 * 720, "1080" => 1920 * 1080, "1440" => 2560 * 1440, _ => int.MaxValue } }),
            new GraphicsOption("antialiasing", Loc.N("Smooth edges"),
                Loc.N("FXAA is cheap and a little soft; MSAA is sharper and costs more."),
                new[] { ("off", Loc.N("Off")), ("fxaa", "FXAA"), ("msaa2", "MSAA 2x"), ("msaa4", "MSAA 4x") },
                p => p.Msaa switch { Viewport.Msaa.Disabled => p.ScreenAA == Viewport.ScreenSpaceAAEnum.Fxaa ? "fxaa" : "off", Viewport.Msaa.Msaa2X => "msaa2", _ => "msaa4" },
                (p, v) => p with
                {
                    Msaa = v switch { "msaa2" => Viewport.Msaa.Msaa2X, "msaa4" => Viewport.Msaa.Msaa4X, _ => Viewport.Msaa.Disabled },
                    ScreenAA = v == "fxaa" ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled,
                }),
            new GraphicsOption("shadows", Loc.N("Shadows"),
                Loc.N("How sharp and soft the sun's shadows are, and how far off they are still drawn."),
                new[] { ("lowest", Loc.N("Lowest")), ("low", Loc.N("Low")), ("medium", Loc.N("Medium")), ("high", Loc.N("High")) },
                p => p.ShadowDistance == GraphicsFeature.Lowest.ShadowDistance ? "lowest" : p.ShadowDistance == GraphicsFeature.Low.ShadowDistance ? "low" : p.ShadowDistance == GraphicsFeature.Medium.ShadowDistance ? "medium" : "high",
                (p, v) =>
                {
                    var from = v switch { "lowest" => GraphicsFeature.Lowest, "low" => GraphicsFeature.Low, "medium" => GraphicsFeature.Medium, _ => GraphicsFeature.High };
                    return p with { ShadowAtlas = from.ShadowAtlas, SoftShadows = from.SoftShadows, ShadowSplits = from.ShadowSplits, ShadowDistance = from.ShadowDistance };
                }),
            new GraphicsOption("water", Loc.N("Water"),
                Loc.N("Detailed: foam round posts, reeds and swimmers, and what is under water shimmers. Simple is faster."),
                new[] { ("simple", Loc.N("Simple")), ("detailed", Loc.N("Detailed")) },
                p => p.DetailedWater ? "detailed" : "simple", (p, v) => p with { DetailedWater = v == "detailed" }),
            new GraphicsOption("reach", Loc.N("Small things"),
                Loc.N("From how far plants, furniture and other small things are drawn."),
                new[] { ("nearest", Loc.N("Nearest")), ("near", Loc.N("Near")), ("medium", Loc.N("Medium")), ("far", Loc.N("Far")) },
                p => p.Reach == GraphicsFeature.Lowest.Reach ? "nearest" : p.Reach == GraphicsFeature.Low.Reach ? "near" : p.Reach == GraphicsFeature.Medium.Reach ? "medium" : "far",
                (p, v) => p with { Reach = v switch { "nearest" => GraphicsFeature.Lowest.Reach, "near" => GraphicsFeature.Low.Reach, "medium" => GraphicsFeature.Medium.Reach, _ => GraphicsFeature.High.Reach } }),
            new GraphicsOption("ssao", Loc.N("Soft corners"),
                Loc.N("Gentle shade in corners and where things stand on the ground (ambient occlusion)."),
                OffOn, p => Word(p.Ssao), (p, v) => p with { Ssao = v == "on" }),
            new GraphicsOption("glow", Loc.N("Glow"),
                Loc.N("Light spills a little round lamps, fires and the sun."),
                OffOn, p => Word(p.Glow), (p, v) => p with { Glow = v == "on" }),
            new GraphicsOption("framerate", Loc.N("Frames a second"),
                Loc.N("The most that are drawn. Fewer keep a laptop cool, and a cool one does not slow down."),
                new[] { ("30", "30"), ("60", "60"), ("free", Loc.N("No limit")) },
                p => p.MaxFps switch { 30 => "30", 60 => "60", _ => "free" },
                (p, v) => p with { MaxFps = v switch { "30" => 30, "60" => 60, _ => 0 } }),
        };

        public static GraphicsOption Find(string key) => All.FirstOrDefault(o => o.Key == key);
    }
}
