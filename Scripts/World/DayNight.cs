// The time of day and everything it drives: the sun / moon light, the sky colours (sky.gdshader), the ambient light,
// the fog and the global hw_night (windows and lanterns glow); and what the weather (Skies/WeatherFeature.cs) makes of
// them. One in-game hour lasts MinutesPerHour real minutes. Nights stay bright and blue enough to keep playing. Also the wind
// that drifts the clouds (Skies/CloudDome.cs, Clouds.cs), and the sky colours they read. And the northern lights: some nights (WorldLayout.NorthernLights), seen
// from the north of the world (WorldLayout.Latitude), in the sky and as a breath of green in the night's light.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Skies.Model;

namespace Hearthwick.World
{
    public sealed partial class DayNight : Node3D
    {
        public float Hour = 9f;
        public float MinutesPerHour = 1f;
        public bool Frozen;
        public int Day = 1;

        public DirectionalLight3D Sun { get; private set; }
        public WorldEnvironment Env { get; private set; }
        ShaderMaterial skyMat;
        int lastHour = -1;

        // the current sky, for the clouds (sRGB colours, directions toward the sun / moon / the light of the moment)
        public Color SkyTop { get; private set; }
        public Color SkyHorizon { get; private set; }
        public Color SkyGround { get; private set; }
        public Color SkyGlow { get; private set; }
        public float SkyGlowAmount { get; private set; }
        public Color CloudLit { get; private set; }
        public Color CloudShade { get; private set; }
        public Color CloudRim { get; private set; }
        public Vector3 SunDir { get; private set; } = Vector3.Up;
        public Vector3 MoonDir { get; private set; } = Vector3.Down;
        /// <summary>What lights the clouds: the sun, or the moon once the sun is well below the horizon.</summary>
        public Vector3 LightDir { get; private set; } = Vector3.Up;

        /// <summary>The storm at the world's end around the player (World/Storm.cs sets it): 0 none .. 1 nothing to be
        /// seen but white.</summary>
        public float Mist;
        bool misty;
        /// <summary>How far into a cave the camera is (Caves/CavesFeature.cs sets it): 0 out in the day .. 1 deep in,
        /// where the sun and the sky give way to the cave's own dim, cold light and the dark closes in.</summary>
        public float Underground;
        bool wasUnder;
        /// <summary>How far the camera is into the dwarves' halls (Dwarves/HallsFeature.cs sets it), 0..1: a city lit by its own
        /// lamps and molten metal, whatever the hour; the sun and the sky are not there at all.</summary>
        public float Halls;
        /// <summary>How far down their mine it is (Dwarves/MineFeature.cs sets it), 0..1: next to no light but the lanterns'.</summary>
        public float Mine;
        bool wasHalls;
        static readonly Color HallsLight = new(0.86f, 0.74f, 0.72f), HallsFog = new(0.17f, 0.125f, 0.14f), MineLight = new(0.62f, 0.6f, 0.72f), MineFog = new(0.035f, 0.03f, 0.04f);
        const float HallsLightEnergy = 0.8f, HallsFogDensity = 0.0032f, MineLightEnergy = 0.34f, MineFogDensity = 0.012f;
        /// <summary>How far under water the camera is (Diving/DivingFeature.cs sets both): 0 above the surface .. 1 under
        /// it, and how deep (metres). The light comes down teal from the surface and dims with the depth, and the water
        /// closes in a few tens of metres off.</summary>
        public float Submerged, SubmergedDepth;
        /// <summary>How far the camera is into the clear, still water of the nereids' grounds, 0..1: under water it is bluer
        /// there and one sees much further, so the palace is seen from across its grounds.</summary>
        public float Lagoon;
        /// <summary>How far the camera is into the thin, pearly sea mist that hangs round the nereids' island, 0..1.</summary>
        public float Haze;
        const float HazeMist = 0.07f;
        static readonly Color HazeColor = new(0.72f, 0.8f, 0.84f);
        /// <summary>How thick the water round the camera is (the fog's density).</summary>
        public float Murk { get; private set; }
        /// <summary>How much of a mermaid's eyes the player has (Diving/MermaidFeature.cs sets it, 0..1): she sees about
        /// twice as far under water as a diver, the deep is a rich blue, and the nights stay light enough to swim by.</summary>
        public float SeaEyes;
        /// <summary>Building on the seabed: the water as clear as glass (1), so a whole plot is seen from above.</summary>
        public float SeaClear;
        /// <summary>The water's colour round the camera when it is under it.</summary>
        public Color WaterColor { get; private set; } = ShallowWater;
        bool wasSubmerged;
        /// <summary>What the storm adds to the fog's density right now, and the colour it turns the fog (for what is
        /// drawn without the world's fog: the clouds).</summary>
        public float MistDensity { get; private set; }
        public Color MistColor { get; private set; } = new(0.9f, 0.93f, 0.97f);
        /// <summary>The fog's density on a clear day and in the thick of the storm.</summary>
        const float ClearFog = 0.0006f, StormFog = 0.085f;
        /// <summary>A cave's own light and fog (Underground).</summary>
        static readonly Color CaveLight = new(0.47f, 0.52f, 0.64f), CaveFog = new(0.1f, 0.12f, 0.17f);
        const float CaveLightEnergy = 0.5f, CaveFogDensity = 0.03f;
        /// <summary>The water's own colour near the surface and far down, and how thick it is (fog density) just under the
        /// surface; it thickens with the depth.</summary>
        static readonly Color ShallowWater = new(0.13f, 0.45f, 0.52f), DeepWater = new(0.02f, 0.1f, 0.17f), LagoonWater = new(0.06f, 0.3f, 0.42f);
        const float WaterFog = 0.044f, WaterFogDepth = 0.0009f;
        /// <summary>The same as a mermaid sees it (SeaEyes).</summary>
        static readonly Color ShallowEyes = new(0.14f, 0.52f, 0.63f), DeepEyes = new(0.025f, 0.15f, 0.33f);
        const float EyesFog = 0.024f, EyesFogDepth = 0.00032f;

        /// <summary>The weather where the camera is (Skies/WeatherFeature.cs sets it): the clouds, the grey light under a closed sky,
        /// rain's haze, fog.</summary>
        public Weather Weather = Weather.Of(SkyKind.Fair);
        /// <summary>Lightning lights up the clouds: how brightly now (0 none), and the way it is.</summary>
        public float Flash;
        public Vector3 FlashDir = Vector3.Forward;
        bool flashed;
        /// <summary>The wind (m/s, x east / y south) that drifts the clouds: an ordinary day's, times the weather's.</summary>
        public Vector2 Wind => new Vector2(4.2f, -1.6f) * Weather.Wind;
        /// <summary>How closed and grey the sky is, 0 (sun between the clouds) .. 1.</summary>
        public float Grey { get; private set; }
        /// <summary>Where the light on the ground comes from (LightDir, but never flatter than the shadows are).</summary>
        public Vector3 ShadeDir { get; private set; } = Vector3.Up;
        static readonly Color Slate = new(0.93f, 0.98f, 1.06f);
        /// <summary>The clouds of the sky (World/Clouds.cs makes them), and how far the wind has carried them, metres.</summary>
        public Skies.CloudDome Dome;
        public Vector2 Drift => new((float)driftX, (float)driftZ);
        double driftX, driftZ, skyClock;
        /// <summary>Every change to the sky material marks the sky's radiance map for an update (it only tints the fog), so
        /// the sky uniforms are pushed ten times a second; the clouds drift a fraction of a pixel between two pushes.</summary>
        const double SkyPushInterval = 0.1;
        double sinceSkyPush = double.MaxValue;

        // keyframes over the day: hour, sky top, horizon, the glow around the sun (colour, amount), light colour and energy,
        // ambient colour and energy, cloud colours (lit, shaded)
        readonly record struct Key(float H, Color Top, Color Hor, Color Glow, float GlowAmt, Color Light, float Energy,
            Color Amb, float AmbE, Color CloudLit, Color CloudShade);

        static readonly Key[] Keys =
        {
            K(0f,    "#141b42", "#2f3b72", "#3a4580", 0f,    "#8fa6e8", 0.28f, "#5d6fb0", 0.42f, "#56628f", "#252c55"),
            K(5f,    "#1c2655", "#4b4f88", "#6a5a90", 0.1f,  "#9aa8e0", 0.25f, "#6672b0", 0.42f, "#646a9a", "#2e3463"),
            K(6.5f,  "#7090d0", "#ffbf94", "#ff9a62", 0.95f, "#ffa866", 0.74f, "#a894bc", 0.44f,  "#ffdcc0", "#a88db8"),
            K(8f,    "#5a9ae2", "#d2e9f7", "#fff1d6", 0.35f, "#ffdfae", 1.0f,  "#a3bce4", 0.44f, "#fffaf0", "#b6c3e0"),
            K(12f,   "#4a8fe6", "#c9e5fa", "#fffbea", 0.25f, "#ffeed0", 1.02f, "#a8c2ea", 0.45f, "#ffffff", "#b7c8e6"),
            K(16f,   "#5394de", "#d3e7f4", "#fff0d2", 0.35f, "#ffdfb0", 1.04f, "#a8bce2", 0.44f, "#fffaf0", "#b9c4e0"),
            K(18.5f, "#6680c6", "#ffb27e", "#ff8c52", 1f,    "#ff9650", 0.84f, "#a88cb4", 0.44f,  "#ffd2a6", "#9a80b2"),
            K(20f,   "#343f80", "#b07a92", "#e8806e", 0.6f,  "#c08ab0", 0.32f, "#7a74b0", 0.4f,  "#c690a8", "#5a5890"),
            K(21.5f, "#151d44", "#2f3d72", "#3a4580", 0f,    "#8fa6e8", 0.28f, "#5d6fb0", 0.42f, "#56628f", "#252c55"),
            K(24f,   "#141b42", "#2f3b72", "#3a4580", 0f,    "#8fa6e8", 0.28f, "#5d6fb0", 0.42f, "#56628f", "#252c55"),
        };

        static Key K(float h, string top, string hor, string glow, float glowAmt, string light, float energy, string amb, float ambE,
            string cloudLit, string cloudShade) =>
            new(h, C(top), C(hor), C(glow), glowAmt, C(light), energy, C(amb), ambE, C(cloudLit), C(cloudShade));

        static Color C(string h) => Color.FromHtml(h);

        public override void _Ready()
        {
            skyMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sky.gdshader") };
            var env = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                // the radiance map only colours the fog (aerial perspective), so a small one is plenty
                Sky = new Sky { SkyMaterial = skyMat, ProcessMode = Sky.ProcessModeEnum.Automatic, RadianceSize = Sky.RadianceSizeEnum.Size64 },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                TonemapExposure = 1.0f,
                SsaoEnabled = true,
                SsaoRadius = 1.2f,
                SsaoIntensity = 1.6f,
                SsaoPower = 1.4f,
                GlowEnabled = true,
                GlowIntensity = 0.5f,
                GlowBloom = 0.04f,
                GlowHdrThreshold = 1.3f,
                FogEnabled = true,
                FogDensity = ClearFog,
                FogSkyAffect = 0.0f,
                // the far terrain takes the colour of the sky behind it, so the mountains melt into the horizon
                FogAerialPerspective = 0.6f,
                AdjustmentEnabled = true,
                AdjustmentSaturation = 1.1f,
                AdjustmentContrast = 1.08f,
            };
            Env = new WorldEnvironment { Environment = env, Name = "Environment" };
            AddChild(Env);
            // smooth sky gradients: dither the 8-bit output
            GetViewport().UseDebanding = true;
            Sun = new DirectionalLight3D
            {
                Name = "Sun",
                ShadowEnabled = true,
                DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
                DirectionalShadowMaxDistance = 110f,
                ShadowBias = 0.04f,
                ShadowNormalBias = 2.0f,
                ShadowBlur = 1.5f,
                // (wider, the few samples of a soft shadow show as speckles)
                LightAngularDistance = 0.5f,
            };
            AddChild(Sun);
            Apply();
        }

        public override void _Process(double delta)
        {
            if (!GetTree().Paused)
            {
                if (!Frozen)
                {
                    Hour += (float)(delta / (60.0 * MinutesPerHour));
                    if (Hour >= 24f) { Hour -= 24f; Day++; }
                }
                // the clouds drift even when the clock is stopped; wrapped far away (the noise is huge, a jump there is unseen)
                driftX = (driftX + Wind.X * delta) % Skies.CloudDome.Round;
                driftZ = (driftZ + Wind.Y * delta) % Skies.CloudDome.Round;
                skyClock = (skyClock + delta) % 3600.0;
            }
            sinceSkyPush += delta;
            Apply();
        }

        public void SetHour(float h)
        {
            Hour = ((h % 24f) + 24f) % 24f;
            sinceSkyPush = double.MaxValue;
            Apply();
        }

        /// <summary>0 by day .. 1 at night.</summary>
        public float Night { get; private set; }

        /// <summary>The moon this night (Moonlight/Model/Moon.cs: 0 new, 4 full), and how much of its disc is lit (0..1).</summary>
        public int MoonPhase => MoonForce >= 0 ? MoonForce : Moonlight.Model.Moon.Phase(Day, Hour);
        public float MoonLit => Moonlight.Model.Moon.Lit(MoonPhase);
        /// <summary>The look of this phase every night (--moon=0..7); the lilies go by the real one. Negative: as the day has it.</summary>
        public int MoonForce = Args.Has("moon") ? Mathf.Clamp((int)Args.GetFloat("moon", 4f), 0, 7) : -1;

        /// <summary>How bright the northern lights stand in the sky the camera sees (0 none .. 1): at night only, on the
        /// nights they play, and only from the north.</summary>
        public float Aurora { get; private set; }
        /// <summary>0..1: the northern lights play this strongly every night, wherever the camera is (--aurora[=strength],
        /// the sky_debug MCP tool). Negative: as the night and the place have it.</summary>
        public float AuroraForce = Args.Has("aurora") ? Args.GetFloat("aurora", 1f) : -1f;
        static readonly Color AuroraLight = new(0.45f, 0.95f, 0.72f);

        void Apply()
        {
            int i = 0;
            while (i < Keys.Length - 2 && Hour >= Keys[i + 1].H) i++;
            var a = Keys[i]; var b = Keys[i + 1];
            float t = Mathf.Clamp((Hour - a.H) / (b.H - a.H), 0f, 1f);
            t = t * t * (3 - 2 * t);
            var top = a.Top.Lerp(b.Top, t);
            var hor = a.Hor.Lerp(b.Hor, t);
            var light = a.Light.Lerp(b.Light, t);
            float energy = Mathf.Lerp(a.Energy, b.Energy, t);
            var amb = a.Amb.Lerp(b.Amb, t);
            float ambE = Mathf.Lerp(a.AmbE, b.AmbE, t);

            // a closed sky: the blue and the sunset go out of it, the light comes from all over, dimmer the harder it rains
            var we = Weather;
            float grey = Grey = Mathf.SmoothStep(0.6f, 0.95f, we.Cover), dark = grey * Mathf.Max(we.Rain * 0.65f, we.Thunder);
            float bright = hor.Luminance;
            if (grey > 0f)
            {
                float dim = 1f - 0.34f * dark;
                top = top.Lerp(Tone(Slate, bright * 0.7f * dim), grey * 0.92f);
                hor = hor.Lerp(Tone(Slate, bright * 0.9f * dim), grey * 0.9f);
                light = light.Lerp(Tone(Slate, light.Luminance), grey * 0.8f);
                amb = amb.Lerp(Tone(Slate, amb.Luminance), grey * 0.45f);
                energy *= Mathf.Lerp(1f, 0.36f, grey) * (1f - 0.25f * dark);
                ambE *= 1f + 0.24f * grey - 0.16f * dark;
            }
            else energy *= 1f + 0.05f * (1f - Mathf.SmoothStep(0.12f, 0.34f, we.Cover));

            // sun path: rises in the east (+x) at 6, highest at 13, sets in the west at 20; the moon opposite
            float dayT = (Hour - 6f) / 14f;               // 0..1 over the day
            float sunEl = Mathf.Sin(Mathf.Clamp(dayT, -0.2f, 1.2f) * Mathf.Pi) * 62f;
            float sunAz = Mathf.Lerp(-100f, 100f, Mathf.Clamp(dayT, -0.2f, 1.2f));
            bool day = Hour >= 5.6f && Hour <= 20.4f;
            Night = day ? Mathf.Clamp(1f - Mathf.Min(Hour - 5.6f, 20.4f - Hour) / 1.2f, 0f, 1f) : 1f;
            // (a full moon throws shadows, without one the night is the stars' own: darker, never too dark to walk about in)
            float moonLit = MoonLit;
            energy *= Mathf.Lerp(1f, Mathf.Lerp(0.5f, 1.4f, moonLit), Night);
            ambE *= Mathf.Lerp(1f, Mathf.Lerp(0.87f, 1.06f, moonLit), Night);
            float nightT = Hour >= 20f ? (Hour - 20f) / 10f : (Hour + 4f) / 10f;
            float moonEl = Mathf.Sin(Mathf.Clamp(nightT, 0f, 1f) * Mathf.Pi) * 50f + 10f;
            float moonAz = Mathf.Lerp(-80f, 80f, nightT);
            var sunDir = DirFrom(sunAz, sunEl);
            var moonDir = DirFrom(moonAz, moonEl);
            var lightDir = Night > 0.5f ? moonDir : sunDir;
            // keep the light a little above the horizon so long shadows never cover everything
            var ld = lightDir;
            if (ld.Y < 0.22f) ld = new Vector3(ld.X, 0.22f, ld.Z).Normalized();
            Sun.LookAtFromPosition(Vector3.Zero, -ld, Mathf.Abs(ld.Y) > 0.99f ? Vector3.Forward : Vector3.Up);
            Sun.LightColor = light;
            Sun.LightEnergy = energy;
            Sun.ShadowOpacity = Mathf.Lerp(0.86f, 0.5f, Night) * (1f - 0.7f * grey);
            ShadeDir = ld;

            SkyTop = top;
            SkyHorizon = hor;
            SkyGround = hor.Darkened(0.1f);   // only seen past the world's edge, but it tints the fog (aerial perspective)
            SkyGlow = a.Glow.Lerp(b.Glow, t);
            SkyGlowAmount = Mathf.Lerp(a.GlowAmt, b.GlowAmt, t) * (1f - 0.88f * grey);
            CloudLit = a.CloudLit.Lerp(b.CloudLit, t);
            CloudShade = a.CloudShade.Lerp(b.CloudShade, t);
            if (grey > 0f)
            {
                CloudLit = CloudLit.Lerp(Tone(Slate, bright * (1f - 0.3f * dark)), grey * 0.9f);
                CloudShade = CloudShade.Lerp(Tone(Slate, bright * 0.7f * (1f - 0.36f * dark)), grey * 0.9f);
            }
            float onClouds = Mathf.Lerp(1f, Mathf.Lerp(0.8f, 1.12f, moonLit), Night);
            CloudLit *= new Color(onClouds, onClouds, onClouds);
            // rims glow in the colour of the light: warm from the sun, silvery from the moon
            CloudRim = light.Lightened(0.2f) * Mathf.Clamp(energy * 1.1f, 0.6f, 1f);
            SunDir = sunDir; MoonDir = moonDir;
            // the clouds keep the sun's light until it is well below the horizon (pink undersides at dusk), then turn
            // smoothly (through overhead) to the moon's
            float toMoon = Mathf.SmoothStep(-0.03f, -0.13f, sunDir.Y);
            var cl = sunDir * (1f - toMoon) + moonDir * toMoon;
            LightDir = cl.LengthSquared() > 1e-4f ? cl.Normalized() : Vector3.Up;
            // the northern lights, and their glow on the land
            if (AuroraForce >= 0f) Aurora = AuroraForce * Night;
            else
            {
                var cam = IsInsideTree() ? GetViewport()?.GetCamera3D() : null;
                float lights = Night > 0f && cam != null ? WorldLayout.NorthernLights(Day, Hour) : 0f;
                Aurora = lights > 0f ? lights * Night * WorldLayout.Latitude(cam.GlobalPosition.Z) : 0f;
            }
            amb = amb.Lerp(AuroraLight, Aurora * 0.22f);
            ambE += Aurora * 0.05f;
            // lightning: the land stands in a pale light for a moment
            if (Flash > 0f) { amb = amb.Lerp(new Color(0.8f, 0.86f, 1f), Flash * 0.6f); ambE += Flash * 0.55f; }

            var env = Env.Environment;
            env.AmbientLightColor = amb;
            env.AmbientLightEnergy = ambE;
            env.FogLightColor = hor.Lerp(top, 0.12f);
            env.FogLightEnergy = Mathf.Lerp(1f, 0.6f, Night);
            env.AdjustmentSaturation = 1.1f - 0.08f * grey;
            // rain's haze, and fog: the land goes white, and the sky with it (in the sky's own shader: thinner overhead)
            float veil = Mathf.SmoothStep(0f, 0.6f, we.Fog);
            float clearFog = ClearFog + 0.0007f * we.Rain + 0.0002f * grey + 0.0085f * we.Fog * we.Fog;
            float clearAerial = 0.6f * (1f - Mathf.Min(1f, veil * 1.2f));
            if (veil > 0f) env.FogLightColor = env.FogLightColor.Lerp(Tone(Slate, bright * (0.84f - 0.2f * dark)), veil * 0.7f);
            env.FogDensity = clearFog;
            env.FogAerialPerspective = clearAerial;
            env.FogSkyAffect = 0f;
            MistDensity = clearFog - ClearFog;
            MistColor = env.FogLightColor * env.FogLightEnergy;
            fogVeil = MistDensity;
            fogColor = MistColor;
            // the storm at the world's end (World/Storm.cs): the fog closes in, white, and takes the sky too
            // (and the sea mist round the nereids' island: thinner, pearly)
            float mist = Mathf.Max(Mist, Haze * HazeMist);
            if (mist > 0f || misty)
            {
                misty = mist > 0f;
                var white = new Color(0.9f, 0.93f, 0.97f).Lerp(new Color(0.2f, 0.24f, 0.36f), Night * 0.85f);
                white = white.Lerp(HazeColor * Mathf.Lerp(1f, 0.28f, Night), Haze * (1f - Mathf.Min(1f, Mist * 3f)));
                env.FogLightColor = env.FogLightColor.Lerp(white, Mathf.Min(1f, Mathf.Max(Mist * 2f, Haze * 0.8f)));
                env.FogDensity = Mathf.Lerp(clearFog, StormFog, mist * mist);
                Sun.LightEnergy = energy * (1f - 0.22f * Haze);
                // (the clouds are too far off for the sea mist: in it they would be flat)
                MistDensity += (StormFog - ClearFog) * Mist * Mist;
                MistColor = env.FogLightColor * env.FogLightEnergy;
                env.FogAerialPerspective = Mathf.Lerp(clearAerial, 0f, Mathf.Min(1f, mist * 2.5f));
                env.FogSkyAffect = Mathf.Min(1f, Mathf.Max(Mist * 1.5f, 0.22f * Haze));
            }
            // a cave: the sun does not reach in, the light is the cave's own (dim, cold), the far end is dark
            if (Underground > 0f || wasUnder)
            {
                wasUnder = Underground > 0f;
                float u = Underground;
                Sun.LightEnergy = energy * (1f - u);
                env.AmbientLightColor = amb.Lerp(CaveLight, u);
                env.AmbientLightEnergy = Mathf.Lerp(ambE, CaveLightEnergy, u);
                env.FogLightColor = env.FogLightColor.Lerp(CaveFog, u);
                env.FogLightEnergy = Mathf.Lerp(env.FogLightEnergy, 0.35f, u);
                if (!misty) env.FogDensity = Mathf.Lerp(clearFog, CaveFogDensity, u);
                env.FogAerialPerspective = Mathf.Lerp(env.FogAerialPerspective, 0f, u);
            }
            // the dwarves' halls: no sun (nor its shadows to draw), a dusk of their own between the lamps, their haze
            if (Halls > 0f || wasHalls)
            {
                wasHalls = Halls > 0f;
                float u = Halls;
                Sun.LightEnergy *= 1f - u;
                Sun.Visible = u < 1f;
                env.AmbientLightColor = env.AmbientLightColor.Lerp(HallsLight.Lerp(MineLight, Mine), u);
                env.AmbientLightEnergy = Mathf.Lerp(env.AmbientLightEnergy, Mathf.Lerp(HallsLightEnergy, MineLightEnergy, Mine), u);
                env.FogLightColor = env.FogLightColor.Lerp(HallsFog.Lerp(MineFog, Mine), u);
                env.FogLightEnergy = Mathf.Lerp(env.FogLightEnergy, 1f, u);
                env.FogDensity = Mathf.Lerp(env.FogDensity, Mathf.Lerp(HallsFogDensity, MineFogDensity, Mine), u);
                env.FogAerialPerspective = Mathf.Lerp(env.FogAerialPerspective, 0f, u);
                env.FogSkyAffect = Mathf.Lerp(env.FogSkyAffect, 1f, u);
            }
            // under water: the daylight that is left at this depth, teal; the water closes in (from what the fog would be
            // this frame without it)
            if (Submerged > 0f || wasSubmerged)
            {
                wasSubmerged = Submerged > 0f;
                float sub = Submerged, eyes = SeaEyes, lit = Mathf.Exp(-SubmergedDepth / Mathf.Lerp(28f, 48f, eyes));
                var water = DeepWater.Lerp(DeepEyes, eyes).Lerp(ShallowWater.Lerp(ShallowEyes, eyes), lit) * Mathf.Lerp(1f, Mathf.Lerp(0.3f, 0.5f, eyes), Night);
                water = water.Lerp(LagoonWater * Mathf.Lerp(0.55f, 1f, lit), Lagoon * 0.8f);
                WaterColor = water;
                float fog = env.FogDensity, aerial = env.FogAerialPerspective, sky = env.FogSkyAffect;
                Sun.LightEnergy *= Mathf.Lerp(1f, (0.3f + 0.7f * lit) * (1f + 0.1f * Lagoon), sub);
                env.AmbientLightColor = env.AmbientLightColor.Lerp(water.Lightened(0.35f), sub * 0.85f);
                env.AmbientLightEnergy *= Mathf.Lerp(1f, Mathf.Lerp(0.55f + 0.45f * lit, 0.68f + 0.5f * lit, eyes), sub);
                env.AmbientLightEnergy = Mathf.Max(env.AmbientLightEnergy, (0.34f + 0.2f * lit) * eyes * sub);
                env.FogLightColor = env.FogLightColor.Lerp(water, sub);
                env.FogLightEnergy = Mathf.Lerp(env.FogLightEnergy, 1f, sub);
                env.FogDensity = Mathf.Lerp(fog, Mathf.Lerp(WaterFog + SubmergedDepth * WaterFogDepth, EyesFog + SubmergedDepth * EyesFogDepth, eyes) * (1f - 0.8f * SeaClear) * (1f - 0.6f * Lagoon * (1f - eyes)), sub);
                Murk = env.FogDensity;
                env.FogAerialPerspective = Mathf.Lerp(aerial, 0f, sub);
                env.FogSkyAffect = Mathf.Lerp(sky, 1f, sub);
            }
            if (Flash > 0f || flashed) { flashed = Flash > 0f; sinceSkyPush = double.MaxValue; }
            if (sinceSkyPush >= SkyPushInterval) { sinceSkyPush = 0; PushSky(top, hor, light.Lightened(0.3f)); }
            PushShade(hor, light, energy);
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_night"), Mathf.Max(Night, Halls));   // (down there the windows and lamps shine all day)
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_time"), (float)FilmFeature.Seconds);

            int hr = (int)Hour;
            if (hr != lastHour) { lastHour = hr; Core.Events.Emit(Core.Events.HourChanged, hr); }
        }

        float fogVeil;
        Color fogColor;

        /// <summary>A colour as light as asked (its luminance as Godot has it).</summary>
        static Color Tone(Color c, float bright) { float k = bright / Mathf.Max(0.001f, c.Luminance); return new Color(c.R * k, c.G * k, c.B * k); }

        static readonly Color Turf = new(0.5f, 0.52f, 0.3f), SnowLit = new(0.86f, 0.9f, 1f);
        Vector4 skyWas, bounceWas;

        /// <summary>What the models' shaders take from the sky besides the lights themselves (Shaders/shade.gdshaderinc): its colour
        /// for what shines, and the sun thrown back up by the ground, green in the valley, white over the snow.</summary>
        void PushShade(Color hor, Color light, float energy)
        {
            var at = IsInsideTree() ? GetViewport()?.GetCamera3D()?.GlobalPosition : null;
            float snow = at is { } p ? WorldLayout.North(p.X, p.Z) : 0f;
            float open = (1f - Underground) * (1f - Halls), dry = 1f - Submerged;
            var sky = hor.Lerp(new Color(1f, 1f, 1f), 0.12f).SrgbToLinear() * (0.95f * (0.15f + 0.85f * open));
            var ground = (Turf.Lerp(SnowLit, snow) * light).SrgbToLinear() * (energy * 0.62f * open);
            if (Submerged > 0f)
            {
                var water = WaterColor.Lightened(0.25f).SrgbToLinear();
                sky = sky.Lerp(water * 1.4f, Submerged);
                ground = ground.Lerp(water * 0.5f, Submerged);
            }
            Vector4 s = new(sky.R, sky.G, sky.B, 1f), b = new(ground.R, ground.G, ground.B, dry);
            if ((s - skyWas).LengthSquared() > 1e-7f) { skyWas = s; RenderingServer.GlobalShaderParameterSet(Names.Of("hw_sky"), s); }
            if ((b - bounceWas).LengthSquared() > 1e-7f) { bounceWas = b; RenderingServer.GlobalShaderParameterSet(Names.Of("hw_bounce"), b); }
        }

        void PushSky(Color top, Color hor, Color sunColor)
        {
            skyMat.SetShaderParameter(Names.Of("top_color"), top);
            skyMat.SetShaderParameter(Names.Of("horizon_color"), hor);
            skyMat.SetShaderParameter(Names.Of("ground_color"), SkyGround);
            skyMat.SetShaderParameter(Names.Of("sun_color"), sunColor);
            skyMat.SetShaderParameter(Names.Of("glow_color"), SkyGlow);
            skyMat.SetShaderParameter(Names.Of("glow_amount"), SkyGlowAmount);
            skyMat.SetShaderParameter(Names.Of("cloud_lit"), CloudLit);
            skyMat.SetShaderParameter(Names.Of("cloud_shade"), CloudShade);
            skyMat.SetShaderParameter(Names.Of("cloud_rim"), CloudRim);
            skyMat.SetShaderParameter(Names.Of("night"), Night);
            skyMat.SetShaderParameter(Names.Of("sun_dir"), SunDir);
            skyMat.SetShaderParameter(Names.Of("moon_dir"), MoonDir);
            skyMat.SetShaderParameter(Names.Of("moon_phase"), MoonPhase / (float)Moonlight.Model.Moon.Nights);
            skyMat.SetShaderParameter(Names.Of("starlight"), Mathf.Lerp(1.4f, 0.8f, MoonLit));
            skyMat.SetShaderParameter(Names.Of("light_dir"), LightDir);
            Dome?.Show(skyMat, Drift);
            skyMat.SetShaderParameter(Names.Of("sky_clock"), (float)skyClock);
            skyMat.SetShaderParameter(Names.Of("aurora"), Aurora);
            skyMat.SetShaderParameter(Names.Of("grey"), Grey);
            skyMat.SetShaderParameter(Names.Of("veil"), fogVeil);
            skyMat.SetShaderParameter(Names.Of("veil_color"), fogColor);
            skyMat.SetShaderParameter(Names.Of("flash"), new Vector4(FlashDir.X, FlashDir.Y, FlashDir.Z, Flash));
        }

        /// <summary>The sky is told of everything again this frame (another panorama of clouds is shown from now on).</summary>
        public void PushSkyNow() { sinceSkyPush = double.MaxValue; Apply(); }

        static Vector3 DirFrom(float azDeg, float elDeg)
        {
            float az = Mathf.DegToRad(azDeg), el = Mathf.DegToRad(elDeg);
            // azimuth 0 = south (+z), -90 = east (+x)... east is +x: rises there
            return new Vector3(-Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el) * 0.6f + 0.3f).Normalized();
        }

        public string Clock => $"{(int)Hour:00}:{(int)((Hour % 1f) * 60f):00}";
    }
}
