// The weather where the camera is (the timeline is Skies/Model/Weather.cs: a function of the seed and the shared clock, so
// nothing is sent or saved): the valley's, or in the north what the snowfall makes of the sky, passing from the one to the
// other at the snow line. It is told to the clock's light, fog and sky (World/DayNight.cs), to the clouds (World/Clouds.cs) and
// to the shaders (hw_weather, hw_cloud: Shaders/weather.gdshaderinc: wet ground, puddles, the clouds' shadows), and Rain.cs lets
// it rain, Rainbow.cs the rainbow after it. Lightning flickers in the clouds of a thunderstorm, at hours the seed knows too.
//
// How much of it is shown is each player's own (the graphics' row "Weather", GraphicsPreset.Weather): Off is the sky with a few
// clouds and nothing else, whatever the weather is; Simple has less rain, and it does not splash.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Skies.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Skies
{
    [GameFeature("weather", 4)]
    public sealed partial class WeatherFeature : Node3D, IGameFeature, IMcpState
    {
        GameWorld world;
        Rain rain;
        Rainbow bow;
        bool headless, mapped;
        double since = double.MaxValue;
        double lastT = -1;
        float flashAge = 99f, flashFar, snow;

        /// <summary>The weather is this whatever the seed has (--weather=rain, the weather MCP tool); null: the seed's.</summary>
        public SkyKind? Force = Args.Has("weather") && Enum.TryParse<SkyKind>(Args.Get("weather"), true, out var k) ? k : null;
        /// <summary>A rainbow this strong whenever the sun is up (--rainbow, the weather MCP tool); negative: when it has rained.</summary>
        public float ForceBow = Args.Has("rainbow") ? Args.GetFloat("rainbow", 1f) : -1f;
        /// <summary>The valley's weather now, whatever is shown of it.</summary>
        public Weather Valley { get; private set; } = Weather.Of(SkyKind.Fair);
        /// <summary>What is in the sky over the camera (with the weather turned off: a few clouds).</summary>
        public Weather Here { get; private set; } = Weather.Of(SkyKind.Fair);
        /// <summary>How far the camera is into the snowy north, 0..1.</summary>
        public float North { get; private set; }
        public static bool Shown => GraphicsFeature.Preset.Weather > 0;

        public void Init(GameWorld w)
        {
            world = w;
            headless = DisplayServer.GetName() == "headless";
            ProcessPriority = -1;   // (before what shows it)
            if (!headless)
            {
                AddChild(rain = new Rain { Name = "Rain", World = w });
                AddChild(bow = new Rainbow { Name = "Rainbow" });
            }
            Look();
        }

        /// <summary>What it is like at a moment, over the valley.</summary>
        Weather Now() => Force is { } f ? Weather.Of(f) with { Wet = f >= SkyKind.Drizzle ? 1f : 0f } : Weather.At(WorldLayout.Seed, world.Time.Day, world.Time.Hour);

        void Look()
        {
            var t = world.Time;
            Valley = Now();
            var cam = IsInsideTree() ? world.Cam?.Camera : null;
            North = cam != null ? WorldLayout.North(cam.GlobalPosition.X, cam.GlobalPosition.Z) : 0f;
            snow = 0f;
            if (!Shown) { Here = Weather.Still(t.Day, t.Hour); t.Weather = Here; return; }
            var here = Valley;
            if (North > 0f && cam != null)
            {
                snow = world.Feature<Snowfall>() is { Force: >= 0f } s ? s.Force : Snowfall.Spell(t.Day, t.Hour);
                float lights = WorldLayout.NorthernLights(t.Day, t.Hour) * WorldLayout.Latitude(cam.GlobalPosition.Z);
                here = Valley.Toward(Weather.Snowy(snow, lights), North);
                // (over the snow it does not rain)
                float dry = 1f - Mathf.SmoothStep(0.15f, 0.6f, North);
                here = here with { Rain = here.Rain * dry, Wet = here.Wet * dry, Thunder = here.Thunder * dry };
            }
            if (ForceBow >= 0f) here = here with { Rainbow = ForceBow };
            Here = here;
            t.Weather = here;
        }

        public override void _Process(double delta)
        {
            if (world?.Time == null) return;
            // (ten times a second is plenty for what takes minutes; at once after a leap of the clock)
            double t = world.Time.Day * 24.0 + world.Time.Hour;
            since += delta;
            if (since > 0.1 || Math.Abs(t - lastT) > 0.1) { since = 0; Look(); }
            Lightning(t, (float)delta);
            lastT = t;
            if (headless) return;
            Tell();
            bow.Stand(world.Time, Here.Rainbow);
        }

        /// <summary>A flash lights up the clouds somewhere round the horizon, twice, softly; the thunder rolls in after it.</summary>
        void Lightning(double t, float dt)
        {
            if (GetTree().Paused) return;
            int n = (int)Math.Floor(t / Weather.Between);
            var (at, yaw, far) = Weather.Flash(WorldLayout.Seed, n);
            if (Here.Thunder > 0.3f && lastT >= 0 && lastT < at && t >= at && t - lastT < 0.1)
            {
                flashAge = 0f; flashFar = far;
                world.Time.FlashDir = new Vector3(Mathf.Sin(yaw), 0.16f + 0.2f * (1f - far), Mathf.Cos(yaw)).Normalized();
                rain?.Thunder(world.Time.FlashDir, far);
            }
            flashAge += dt;
            float f = flashAge > 1.6f ? 0f : 0.75f * Pulse(flashAge, 0.05f, 6f) + 0.55f * Pulse(flashAge - 0.28f, 0.06f, 4.5f);
            world.Time.Flash = f * (1f - 0.5f * flashFar);
        }
        static float Pulse(float t, float rise, float fall) => t <= 0f ? 0f : Mathf.Min(1f, t / rise) * Mathf.Exp(-Mathf.Max(0f, t - rise) * fall);

        /// <summary>What the shaders know of it.</summary>
        void Tell()
        {
            var time = world.Time;
            var dome = time.Dome;
            if (!mapped && dome?.Map != null) { mapped = true; RenderingServer.GlobalShaderParameterSet(Names.Of("hw_cloud_map"), dome.Map); }
            // the clouds' shadows: where the map says a cloud stands along the way to the light
            float dark = mapped && dome != null ? Mathf.Lerp(0.62f, 0.3f, time.Night) * (1f - time.Grey) : 0f;
            var to = time.ShadeDir;
            var off = new Vector2(to.X, to.Z) / Mathf.Max(to.Y, 0.2f) * CloudDome.ShadeHeight - time.Drift;
            off /= CloudDome.MapMetres;
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_weather"), new Vector4(Here.Wet, rain?.Falling ?? 0f, dark, Here.Cover));
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_cloud"), new Vector4(off.X - Mathf.Floor(off.X), off.Y - Mathf.Floor(off.Y), 1f / CloudDome.MapMetres, 0f));
        }

        /// <summary>A rainbow stands there, and the camera looks its way.</summary>
        public bool BowSeen => !headless && Here.Rainbow > 0.45f && bow.Visible && world.Cam?.Camera is { } cam && -cam.GlobalTransform.Basis.Z.Dot(Rainbow.Middle(world.Time.SunDir)) > 0.55f;

        /// <summary>What one would call the weather here (English, shown through Loc).</summary>
        public string Named => snow * North > 0.3f ? Loc.N("Snow") : Here.Kind switch
        {
            SkyKind.Sunny => world.Time.Night > 0.6f ? Loc.N("Clear") : Loc.N("Sunny"), SkyKind.Fair => Loc.N("Fair"), SkyKind.Cloudy => Loc.N("Cloudy"), SkyKind.Overcast => Loc.N("Overcast"),
            SkyKind.Fog => Loc.N("Fog"), SkyKind.Drizzle => Loc.N("Drizzle"), SkyKind.Rain => Loc.N("Rain"), _ => Loc.N("Thunderstorm"),
        };

        /// <summary>The icon for it beside the hour (UI/Icons.cs); null while there is none to speak of.</summary>
        public string Icon => !Shown ? null : Here.Rainbow > 0.4f && world.Time.Night < 0.3f ? "rainbow" : snow * North > 0.3f ? "snow" : Here.Kind switch
        {
            SkyKind.Sunny or SkyKind.Fair => null, SkyKind.Cloudy or SkyKind.Overcast => "cloud", SkyKind.Fog => "fog", SkyKind.Thunder => "thunder", _ => "rain",
        };

        public string StateKey => "weather";
        public JsonNode McpState() => new JsonObject { ["here"] = Named, ["rain"] = Math.Round(Here.Rain, 2), ["fog"] = Math.Round(Here.Fog, 2), ["cover"] = Math.Round(Here.Cover, 2) };

        public void RegisterMcp(McpRegistry r)
        {
            var kinds = Enum.GetNames<SkyKind>().Select(n => n.ToLowerInvariant()).ToArray();
            r.AddSync("weather", "The weather: what is over the valley (valley) and over the camera (here; the snowy north has its own, see snowfall), each 0..1: cover (how much of the " +
                "sky is cloud), deck (closed into one grey), rain, fog, thunder, wet (the ground), rainbow; wind (1 an ordinary day's); what is falling round the camera, and the " +
                "spells of today and tomorrow with the hour each begins. kind makes it that weather until kind: auto gives it back to the seed and the clock (the game's look only: every game " +
                "in a shared world has its own of this). The graphics option weather (off, simple, full) says how much of it is shown.", S.Object(
                    ("kind", S.Str("The weather to have, or auto.", kinds.Append("auto").ToArray())),
                    ("rainbow", S.Num("A rainbow, this strong (0..1) while the sun is up, or -1: when it has rained.", -1, 1))), (c, a) =>
                {
                    if (a.Has("rainbow")) { ForceBow = (float)a.Num("rainbow", -1); Look(); }
                    if (a.Has("kind")) { Force = Enum.TryParse<SkyKind>(a.Str("kind"), true, out var f) ? f : null; Look(); }
                    static JsonObject Of(Weather w) => new()
                    {
                        ["kind"] = w.Kind.ToString().ToLowerInvariant(), ["cover"] = Math.Round(w.Cover, 2), ["deck"] = Math.Round(w.Deck, 2), ["rain"] = Math.Round(w.Rain, 2), ["fog"] = Math.Round(w.Fog, 2),
                        ["thunder"] = Math.Round(w.Thunder, 2), ["wet"] = Math.Round(w.Wet, 2), ["rainbow"] = Math.Round(w.Rainbow, 2), ["wind"] = Math.Round(w.Wind, 2),
                    };
                    static JsonArray Day(int day) => new(Weather.Spells(WorldLayout.Seed, day).Select(s => (JsonNode)$"{(int)s.Hour:00}:{(int)(s.Hour % 1f * 60f):00} {s.Kind.ToString().ToLowerInvariant()}").ToArray());
                    return McpToolResult.Json(new JsonObject
                    {
                        ["named"] = Named, ["forced"] = Force != null, ["shown"] = GraphicsFeature.Preset.Weather switch { 0 => "off", 1 => "simple", _ => "full" },
                        ["valley"] = Of(Valley), ["here"] = Of(Here), ["north"] = Math.Round(North, 2), ["falling"] = Math.Round(rain?.Falling ?? 0f, 2),
                        ["today"] = Day(world.Time.Day), ["tomorrow"] = Day(world.Time.Day + 1),
                    });
                }, mutates: true);
        }
    }
}
