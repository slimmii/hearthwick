// One step of building the world at the start (GameWorld.GenerateSteps, Main): what the loading screen says meanwhile and
// the work. A Worker step runs off the main thread (engine-free work only: the layout, the heights, the caves); the others
// run on it, one a frame, so the window keeps drawing and answering between them. How long each took is remembered
// (user://loading.cfg), so the bar moves at the pace of this machine; the first time it goes by the times of a fast one.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Core
{
    public sealed record LoadStep(string Id, string Text, Action Run, bool Worker = false)
    {
        /// <summary>What the loading screen says while a feature starts (English, shown through Loc).</summary>
        public static string FeatureText(string id) => id switch
        {
            "vegetation" or "lawn" or "sea_garden" => Loc.N("Planting the woods"),
            "dressing" or "decor" or "plots" or "lots" or "ladders" or "seats" => Loc.N("Building the village"),
            "caves" => Loc.N("Digging the caves"),
            "railway" => Loc.N("Laying the railway"),
            "cablecar" or "climbing" or "hold" or "runestones" => Loc.N("Raising the mountains"),
            "villagers" or "residents" => Loc.N("Waking the villagers"),
            "horses" or "ambient" or "dogs" or "herding" => Loc.N("Letting out the animals"),
            "dolphins" or "boats" or "diving" or "sea_crystal" or "shack" or "sea_ruins" or "sea_creatures" or "nereids" or "fishing" => Loc.N("Filling the sea"),
            "harvest" or "traders" or "notices" or "shops" => Loc.N("Opening the market"),
            "weather" or "clouds" => Loc.N("Gathering the clouds"),
            "map" or "minimap" => Loc.N("Drawing the map"),
            _ => Loc.N("Waking the world"),
        };
    }

    /// <summary>A part of a game that was just put into the world (GameWorld.NewGameParts, LoadParts): whose (a feature's id), what the
    /// loading screen says meanwhile, and how much of that feature's is done now (0..1).</summary>
    public readonly record struct LoadPart(string Id, string Text, float Done)
    {
        /// <summary>What its time is kept under.</summary>
        public static string Key(string id) => "load:" + id;
    }

    /// <summary>How long the steps of loading take here (milliseconds), by id: last time's, or a fast machine's.</summary>
    public static class LoadTimes
    {
        const string File = "user://loading.cfg";
        // (an RTX 2060 desktop, seed 1207; a step not in here is a feature that starts at once)
        static readonly Dictionary<string, double> Fast = new()
        {
            ["layout"] = 900, ["heights"] = 850, ["terrain_prepare"] = 3500, ["terrain_rows"] = 400, ["terrain_finish"] = 600,
            ["features"] = 300, ["feature:vegetation"] = 2900, ["feature:dressing"] = 620, ["feature:decor"] = 3000,
            ["feature:lots"] = 230, ["feature:caves"] = 1500, ["feature:railway"] = 680, ["feature:cablecar"] = 180,
            ["feature:boats"] = 80, ["feature:villagers"] = 1430, ["feature:ambient"] = 390, ["feature:dogs"] = 120,
            ["feature:shack"] = 120, ["feature:traders"] = 350, ["feature:shops"] = 280, ["feature:runestones"] = 160,
            ["feature:hold"] = 280, ["feature:nereids"] = 470, ["ready"] = 100,
            // (a game put into the world: the features not in here take next to nothing)
            ["load:lots"] = 1500, ["load:horses"] = 1000, ["load:plots"] = 200,
        };
        static Dictionary<string, double> last;

        public static double Expected(string id, double otherwise = 40)
        {
            if (last == null)
            {
                last = new();
                var cfg = new ConfigFile();
                if (cfg.Load(File) == Error.Ok && cfg.HasSection("ms"))
                    foreach (var k in cfg.GetSectionKeys("ms")) last[k] = (double)cfg.GetValue("ms", k, 0.0);
            }
            if (last.TryGetValue(Key(id), out double ms) && ms > 0) return ms;
            return Fast.TryGetValue(id, out ms) ? ms : otherwise;
        }

        /// <summary>Keeps these times for the next time (a step that runs several times, the terrain's rows, by its mean).</summary>
        public static void Remember(Dictionary<string, (double Ms, int Times)> took)
        {
            var cfg = new ConfigFile();
            cfg.Load(File);   // (the start and a game's load each keep their own)
            foreach (var (id, t) in took)
            {
                double ms = Math.Round(t.Ms / Math.Max(1, t.Times), 1);
                cfg.SetValue("ms", Key(id), ms);
                if (last != null) last[Key(id)] = ms;
            }
            cfg.Save(File);
        }

        // (a config key cannot hold a colon)
        static string Key(string id) => id.Replace(':', '_');
    }
}
