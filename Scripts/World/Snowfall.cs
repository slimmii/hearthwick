// Snow falling in the north: a cloud of flakes around the camera (GPU particles left in the world, so one walks through
// them rather than carrying them along). Each flake falls at its own steady speed, drifts with the wind (Wind, of the
// clock) and flutters on the way down (Shaders/snowflake.gdshader); a heightfield laid round the camera is what they
// land on (the ground, roofs, trees, hats), where they lie and melt. Thicker the deeper into the snow the camera stands (WorldLayout.North) and
// coming in spells: a function of the world's clock, so every game in a multiplayer world has the same weather. Not
// under a roof: while the player is in a room the flakes are hidden.
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    [GameFeature("snowfall", 26)]
    public sealed partial class Snowfall : Node3D, IGameFeature
    {
        const int Flakes = 7000;
        /// <summary>The flakes start in a slab this far around the camera, from Below under it to Above over it, and live
        /// for Life seconds (a flake falls about a metre a second).</summary>
        const float Reach = 20f, Above = 15f, Below = 5f, Life = 17f;
        GameWorld world;
        GpuParticles3D flakes;
        GpuParticlesCollisionHeightField3D ground;
        StandardMaterial3D look;
        ShaderMaterial fall;
        float quiet = 99f;
        /// <summary>0..1: it snows this hard wherever the camera is (--snowfall[=strength], the snowfall MCP tool).
        /// Negative: as the place and the weather have it.</summary>
        public float Force = Args.Has("snowfall") ? Args.GetFloat("snowfall", 1f) : -1f;
        /// <summary>How hard it snows around the camera right now (0 not at all .. 1).</summary>
        public float Falling { get; private set; }

        /// <summary>The weather of the north at a moment of the clock: 0 a clear spell .. 1 snowing hard. Spells of some
        /// hours with clear skies between them; it snows a little over half the time.</summary>
        public static float Spell(int day, float hour)
        {
            float t = day + hour / 24f;
            return Noise.Smooth(-0.3f, 0.55f, MathF.Sin(t * 9.1f + 0.7f) + 0.6f * MathF.Sin(t * 23.3f + 2.1f));
        }

        /// <summary>The wind the snow drifts with at a moment of the clock (m/s, y = 0): it turns and freshens slowly.</summary>
        public static Vector3 Wind(int day, float hour)
        {
            float t = day + hour / 24f;
            float angle = 0.5f + 1.4f * MathF.Sin(t * 5.3f + 0.4f) + 0.5f * MathF.Sin(t * 13.1f);
            float speed = 0.25f + 0.55f * (0.5f + 0.5f * MathF.Sin(t * 17.1f + 1.3f));
            return new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle)) * speed;
        }

        public void Init(GameWorld w)
        {
            world = w;
            // a flake: a soft round dot, unlit (the night dims it below), always facing the camera
            var dot = new GradientTexture2D
            {
                Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
                Gradient = new Gradient { Offsets = new[] { 0f, 0.55f, 1f }, Colors = new[] { Colors.White, Colors.White, new Color(1, 1, 1, 0) } },
            };
            look = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = dot, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, DisableFog = false,
                VertexColorUseAsAlbedo = true, // (the shader fades each flake in, and out as it melts)
            };
            fall = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/snowflake.gdshader") };
            fall.SetShaderParameter("box", new Vector3(Reach, (Above + Below) * 0.5f, Reach));
            flakes = new GpuParticles3D
            {
                Name = "Flakes", Amount = Flakes, Lifetime = Life, Preprocess = Life, ProcessMaterial = fall,
                DrawPass1 = new QuadMesh { Size = new Vector2(0.12f, 0.12f), Material = look },
                LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = false, AmountRatio = 0f,
                // a landed flake lies this far over what it landed on
                CollisionBaseSize = 0.04f,
                // (the flakes stay behind in the world while the emitter follows the camera)
                VisibilityAabb = new Aabb(new Vector3(-80, -60, -80), new Vector3(160, 120, 160)),
            };
            // what they land on: the tops of things round the camera, seen from above
            ground = new GpuParticlesCollisionHeightField3D
            {
                Name = "SnowGround", Size = new Vector3(96f, 80f, 96f), Resolution = GpuParticlesCollisionHeightField3D.ResolutionEnum.Resolution512,
                UpdateMode = GpuParticlesCollisionHeightField3D.UpdateModeEnum.WhenMoved, FollowCameraEnabled = true, Visible = false,
            };
            AddChild(ground);
            AddChild(flakes);
        }

        static readonly StringName WindP = "wind";   // (made once: a string where Godot wants a StringName makes one per call)

        public override void _Process(double delta)
        {
            var cam = world?.Cam?.Camera;
            if (cam == null || flakes == null) return;
            var at = cam.GlobalPosition;
            Falling = Force >= 0f ? Force : WorldLayout.North(at.X, at.Z) * Spell(world.Time.Day, world.Time.Hour);
            // (it does not snow in a cave)
            if (Caves.Caverns.At(at.X, at.Y, at.Z, 0.6f) != null) Falling = 0f;
            flakes.Emitting = Falling > 0.02f;
            if (flakes.Emitting) flakes.AmountRatio = Mathf.Clamp(Falling, 0.05f, 1f);
            var wind = Wind(world.Time.Day, world.Time.Hour);
            fall.SetShaderParameter(WindP, wind);
            // the slab the flakes start in: round the camera, pushed a little the way it looks (more of them in view) and
            // upwind by about how far they drift on the way down
            var ahead = -cam.GlobalTransform.Basis.Z; ahead.Y = 0;
            if (ahead.LengthSquared() > 1e-4f) ahead = ahead.Normalized();
            flakes.GlobalPosition = at + ahead * (Reach * 0.4f) - wind * (Life * 0.35f) + Vector3.Up * ((Above - Below) * 0.5f);
            // not in a room (the roof is off while one is inside); dimmer and bluer by night
            bool inside = false;
            var lots = world.Feature<LotsFeature>();
            if (lots != null) foreach (var l in lots.Lots) if (l.PlayerInside) { inside = true; break; }
            flakes.Visible = !inside;
            // the ground is only drawn for them while some are falling (and a while after, until the last has melted)
            quiet = flakes.Emitting ? 0f : quiet + (float)delta;
            ground.Visible = flakes.Visible && quiet < Life;
            float night = world.Time.Night;
            look.AlbedoColor = new Color(Mathf.Lerp(1f, 0.5f, night), Mathf.Lerp(1f, 0.58f, night), Mathf.Lerp(1f, 0.78f, night), 0.95f);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("snowfall", "The snow falling in the north: how hard it falls around the camera (falling, 0..1), how far north the " +
                "camera is (north) and the weather's spell at this hour (spell). force: 0..1 makes it snow that hard wherever the camera is, " +
                "-1 gives it back to the place and the weather.", S.Object(("force", S.Num("Snowfall forced (0..1), or -1.", -1, 1))), (c, a) =>
                {
                    if (a.Has("force")) Force = (float)a.Num("force", -1);
                    var at = world.Cam?.Camera?.GlobalPosition ?? Vector3.Zero;
                    return McpToolResult.Json(new JsonObject
                    {
                        ["falling"] = Math.Round(Force >= 0f ? Force : WorldLayout.North(at.X, at.Z) * Spell(world.Time.Day, world.Time.Hour), 2),
                        ["north"] = Math.Round(WorldLayout.North(at.X, at.Z), 2), ["snow_here"] = Math.Round(WorldLayout.Snow(at.X, at.Z), 2),
                        ["spell"] = Math.Round(Spell(world.Time.Day, world.Time.Hour), 2), ["forced"] = Force >= 0f,
                        ["region"] = WorldLayout.RegionAt(new P2(at.X, at.Z)),
                    });
                }, mutates: true);
        }
    }
}
