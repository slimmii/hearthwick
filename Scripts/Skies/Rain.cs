// The rain round the camera: streaks that fall through the world (GPU particles left in it, so one walks through them),
// slanting with the wind (Shaders/raindrop.gdshader), each drawn as a thin line along its fall (Shaders/rain.gdshader). With
// the weather at Full they land: a heightfield laid round the camera, as the snow has one, stops them on the ground, on roofs and
// under the trees, where each leaves a little crown of a splash, so under a porch one stands dry. Not in a room (the roof
// is off while one is inside), a cave or under water.
//
// Its sound, and the thunder's, are made in code (Skies/Model/RainSounds.cs): the rain's is heard from all round, muffled
// indoors, under water not at all.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Skies.Model;
using Hearthwick.World;

namespace Hearthwick.Skies
{
    public sealed partial class Rain : Node3D
    {
        const int Full = 6000, Few = 1800;
        /// <summary>The drops start in a slab this far round the camera, from Below under it to Above over it, and live for Life seconds.</summary>
        const float Reach = 15f, Above = 13f, Below = 1f, Life = 1.35f, Speed = 11f;

        public GameWorld World;
        GpuParticles3D drops;
        GpuParticlesCollisionHeightField3D ground;
        ShaderMaterial fall, look;
        int level = -1;
        double quiet = 99;

        /// <summary>How hard it rains round the camera right now, as far as it is seen (0 not at all .. 1).</summary>
        public float Falling { get; private set; }

        public override void _Ready()
        {
            fall = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/raindrop.gdshader") };
            fall.SetShaderParameter(Names.Of("box"), new Vector3(Reach, (Above + Below) * 0.5f, Reach));
            fall.SetShaderParameter(Names.Of("speed"), Speed);
            look = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/rain.gdshader") };
        }

        /// <summary>The particles for the weather's level (made when it first rains, and again when the level changes).</summary>
        void Make(int want)
        {
            level = want;
            drops?.QueueFree(); ground?.QueueFree(); ground = null;
            drops = new GpuParticles3D
            {
                Name = "Drops", Amount = want >= 2 ? Full : Few, Lifetime = Life, ProcessMaterial = fall,
                DrawPass1 = new QuadMesh { Size = Vector2.One, Material = look },
                LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = false, AmountRatio = 0f,
                CollisionBaseSize = 0.02f, FixedFps = 0,
                VisibilityAabb = new Aabb(new Vector3(-40, -40, -40), new Vector3(80, 80, 80)),
            };
            AddChild(drops);
            if (want < 2) return;
            ground = new GpuParticlesCollisionHeightField3D
            {
                Name = "RainGround", Size = new Vector3(44f, 60f, 44f), Resolution = GpuParticlesCollisionHeightField3D.ResolutionEnum.Resolution512,
                UpdateMode = GpuParticlesCollisionHeightField3D.UpdateModeEnum.WhenMoved, FollowCameraEnabled = true,
            };
            AddChild(ground);
        }

        public override void _Process(double delta)
        {
            var cam = World?.Cam?.Camera;
            if (cam == null || GetTree().Paused) return;
            var time = World.Time;
            var at = cam.GlobalPosition;
            float want = time.Weather.Rain;
            bool cave = want > 0f && (Caves.Caverns.At(at.X, at.Y, at.Z, 0.6f) != null || Caves.Caverns.InHalls(at.X, at.Y, at.Z)), room = want > 0f && InRoom();
            bool hidden = cave || room || time.Submerged > 0f;
            Falling = hidden ? 0f : want;
            quiet = Falling > 0.02f ? 0 : quiet + delta;
            if (Falling > 0.02f && level != GraphicsFeature.Preset.Weather) Make(GraphicsFeature.Preset.Weather);
            Hear(delta, cave || time.Submerged > 0f ? 0f : want * (room ? 0.4f : 1f), room);
            if (drops == null) return;
            drops.Emitting = Falling > 0.02f;
            drops.Visible = !hidden && quiet < Life;
            if (ground != null) ground.Visible = drops.Visible;
            if (!drops.Visible) return;
            drops.AmountRatio = Mathf.Clamp(0.15f + 0.85f * Falling, 0.05f, 1f);
            var w = time.Wind.Normalized() * (0.7f + 1.3f * time.Weather.Wind);
            var wind = new Vector3(w.X, 0f, w.Y);
            fall.SetShaderParameter(Names.Of("wind"), wind);
            // the slab they start in: round the camera, more of it where one looks, upwind by half of how far they drift
            var ahead = -cam.GlobalTransform.Basis.Z; ahead.Y = 0;
            if (ahead.LengthSquared() > 1e-4f) ahead = ahead.Normalized();
            drops.GlobalPosition = at + ahead * (Reach * 0.55f) - wind * (Life * 0.5f) + Vector3.Up * ((Above - Below) * 0.5f);
            // the drops take the colour of the sky they fall out of
            var c = time.SkyHorizon.Lightened(0.35f);
            // (whoever builds looks through it at their work, so there it is only a hint)
            float seen = World.Mode is GameMode.Build or GameMode.Plot ? 0.4f : 1f;
            look.SetShaderParameter(Names.Of("tint"), new Color(c.R, c.G, c.B, Mathf.Lerp(0.55f, 0.3f, time.Night) * Mathf.Lerp(0.75f, 1f, Falling) * seen));
            // (a drizzle's are fine and short)
            look.SetShaderParameter(Names.Of("streak"), Mathf.Lerp(0.22f, 0.78f, Falling));
            look.SetShaderParameter(Names.Of("width"), Mathf.Lerp(0.0036f, 0.0075f, Falling));
        }

        bool InRoom()
        {
            if (World.Feature<LotsFeature>() is { } lots) foreach (var l in lots.Lots) if (l.PlayerInside) return true;
            return false;
        }

        // ---- the sound

        const string SettingsFile = "user://settings.cfg";
        static bool? sounds;
        /// <summary>The rain and the thunder are heard (GameSettings; kept).</summary>
        public static bool Sounds
        {
            get
            {
                if (sounds is { } s) return s;
                var cfg = new ConfigFile();
                cfg.Load(SettingsFile);
                return (sounds = (bool)cfg.GetValue("sound", "weather", true)).Value;
            }
            set
            {
                sounds = value;
                var cfg = new ConfigFile();
                cfg.Load(SettingsFile);
                cfg.SetValue("sound", "weather", value);
                cfg.Save(SettingsFile);
            }
        }

        static Task<AudioStreamWav> openLoop, roofLoop, clapFar, clapNear;
        AudioStreamPlayer open, roof;
        float openVol, roofVol;
        readonly List<(double In, Vector3 From, float Far)> coming = new();

        /// <summary>The rain is as loud as it falls: from all round in the open, on the roof when there is one.</summary>
        void Hear(double delta, float loud, bool muffled)
        {
            if (!Sounds) loud = 0f;
            float k = 1f - Mathf.Exp(-(float)delta * 2.5f);
            openVol = Mathf.Lerp(openVol, muffled ? loud * 0.12f : loud, k);
            roofVol = Mathf.Lerp(roofVol, muffled ? loud : 0f, k);
            Loop(ref open, ref openLoop, RainSounds.RenderRain, openVol, 0.2f);
            Loop(ref roof, ref roofLoop, RainSounds.RenderRoof, roofVol, 0.34f);
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                var (left, from, far) = coming[i];
                left -= delta;
                if (left > 0) { coming[i] = (left, from, far); continue; }
                var clap = far > 0.45f ? SeaLife.SeaSound.Get(ref clapFar, () => RainSounds.RenderThunder(0.1f, 3)) : SeaLife.SeaSound.Get(ref clapNear, () => RainSounds.RenderThunder(0.85f, 8));
                if (clap == null) { if (left < -2) coming.RemoveAt(i); else coming[i] = (left, from, far); continue; }
                coming.RemoveAt(i);
                // (from where the flash was, as loud however far the camera goes meanwhile)
                var p = new AudioStreamPlayer3D
                {
                    Stream = clap, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, PanningStrength = 0.6f, PitchScale = 0.86f + 0.3f * (float)GD.Randf(),
                    VolumeDb = Mathf.LinearToDb(Mathf.Lerp(0.8f, 0.34f, far) * (muffled ? 0.5f : 1f)),
                };
                AddChild(p);
                p.GlobalPosition = World.Cam.Camera.GlobalPosition + from * 40f;
                p.Finished += p.QueueFree;
                p.Play();
            }
        }

        void Loop(ref AudioStreamPlayer at, ref Task<AudioStreamWav> made, Func<float[]> render, float loud, float full)
        {
            if (loud < 0.01f) { if (at is { Playing: true }) at.Stop(); return; }
            if (at == null)
            {
                if (SeaLife.SeaSound.Get(ref made, render) is not { } wav) return;
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopBegin = 0; wav.LoopEnd = wav.Data.Length / 2;
                AddChild(at = new AudioStreamPlayer { Stream = wav });
            }
            at.VolumeDb = Mathf.LinearToDb(loud * full);
            if (!at.Playing) at.Play();
        }

        /// <summary>The thunder after a flash: from is the way to it, far how far off it is (0..1), and so how long it takes.</summary>
        public void Thunder(Vector3 from, float far)
        {
            if (!Sounds || World.Time.Submerged > 0f || World.Time.Underground > 0.5f) return;
            coming.Add((0.5 + far * 4.0, from, far));
        }
    }
}
