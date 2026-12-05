// Snow falling in the north: a cloud of flakes around the camera (GPU particles left in the world, so one walks through
// them rather than carrying them along), thicker the deeper into the snow the camera stands (WorldLayout.North) and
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
        const int Flakes = 3000;
        /// <summary>The flakes start in a slab this far around the camera and this high above it, and fall for Life seconds.</summary>
        const float Reach = 20f, Above = 14f, Life = 10f;
        GameWorld world;
        GpuParticles3D flakes;
        StandardMaterial3D look;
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
            };
            var fall = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(Reach, 1.5f, Reach),
                // down and a little with the wind, each flake wandering on its own
                Direction = new Vector3(0.22f, -1f, -0.06f), Spread = 14f, InitialVelocityMin = 1.5f, InitialVelocityMax = 2.6f,
                Gravity = new Vector3(0.12f, -0.15f, 0f), ScaleMin = 0.55f, ScaleMax = 1.5f,
                TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.5f, TurbulenceNoiseScale = 2.5f, TurbulenceInfluenceMin = 0.04f, TurbulenceInfluenceMax = 0.14f,
            };
            flakes = new GpuParticles3D
            {
                Name = "Flakes", Amount = Flakes, Lifetime = Life, Preprocess = Life, ProcessMaterial = fall,
                DrawPass1 = new QuadMesh { Size = new Vector2(0.12f, 0.12f), Material = look },
                LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = false, AmountRatio = 0f,
                // (the flakes stay behind in the world while the emitter follows the camera)
                VisibilityAabb = new Aabb(new Vector3(-80, -60, -80), new Vector3(160, 120, 160)),
            };
            AddChild(flakes);
        }

        public override void _Process(double delta)
        {
            var cam = world?.Cam?.Camera;
            if (cam == null || flakes == null) return;
            var at = cam.GlobalPosition;
            Falling = Force >= 0f ? Force : WorldLayout.North(at.X, at.Z) * Spell(world.Time.Day, world.Time.Hour);
            flakes.Emitting = Falling > 0.02f;
            if (flakes.Emitting) flakes.AmountRatio = Mathf.Clamp(Falling, 0.05f, 1f);
            // the slab the flakes start in: over the camera, pushed a little the way it looks (more of them in view)
            var ahead = -cam.GlobalTransform.Basis.Z; ahead.Y = 0;
            if (ahead.LengthSquared() > 1e-4f) ahead = ahead.Normalized();
            flakes.GlobalPosition = at + ahead * (Reach * 0.4f) + Vector3.Up * Above;
            // not in a room (the roof is off while one is inside); dimmer and bluer by night
            bool inside = false;
            var lots = world.Feature<LotsFeature>();
            if (lots != null) foreach (var l in lots.Lots) if (l.PlayerInside) { inside = true; break; }
            flakes.Visible = !inside;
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
