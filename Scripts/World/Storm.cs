// The storm at the world's end (where it stands: WorldLayout.Storm, World/WorldLayout.Edge.cs). Walking, riding,
// climbing or swimming toward the edge of the world one comes into mist; it thickens, snow drives out of it against
// one, the going gets slow, and where the storm is at its worst (WorldLayout.Lost) it throws the player down. They
// wake up on the plaza of the nearest town, their horse coming after them (a rowboat drifts back to its mooring). It is each player's own: the others see
// them fall (the lying pose goes with their state) and be gone.
//
// The look: the fog closes in and turns white, over the sky too (DayNight.Mist), streaks of snow fly on the wind out
// of the storm (GPU particles round the camera), and the screen whites out (StormVeil) as the player goes down.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Boats;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.UI;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    public enum StormPhase { None, Falling, Out, Waking }

    [GameFeature("storm", 330)]
    public sealed partial class Storm : Node3D, IGameFeature
    {
        const int Flakes = 2600;
        /// <summary>The flakes fly for Life seconds at about Speed, started in a box of Reach round the camera.</summary>
        const float Reach = 24f, Life = 2.4f, Speed = 13f;
        /// <summary>Going down takes this long, then the screen stays white, then waking up takes this long.</summary>
        const float FallTime = 2.6f, OutTime = 1.1f, WakeTime = 3.4f;

        GameWorld world;
        GpuParticles3D flakes;
        ParticleProcessMaterial fall;
        StandardMaterial3D look;
        StormVeil veil;
        float phaseT, warned = -100f, clock;
        Boats.Model.Mooring boatHome;
        Vector3 fellAt;
        bool fellAtSea;
        bool asked;   // (not the storm: they were stuck, and asked to be carried off)
        Horse horse;

        /// <summary>0..1: the storm is this thick wherever the player is (--storm[=strength], the storm_state MCP tool):
        /// the look only, nobody is thrown down by it. Negative: as the place has it.</summary>
        public float Force = Args.Has("storm") ? Args.GetFloat("storm", 1f) : -1f;
        /// <summary>How thick the storm is around the player right now (0 none .. 1).</summary>
        public float Strength { get; private set; }
        public StormPhase Phase { get; private set; }
        /// <summary>The town the player was last carried to.</summary>
        public Town CarriedTo { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            // a streak of snow: a soft dot drawn out along the way it flies
            var dot = new GradientTexture2D
            {
                Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
                Gradient = new Gradient { Offsets = new[] { 0f, 0.4f, 1f }, Colors = new[] { Colors.White, Colors.White, new Color(1, 1, 1, 0) } },
            };
            look = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = dot, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true,
            };
            fall = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(Reach, 7f, Reach),
                Direction = new Vector3(1f, -0.12f, 0f), Spread = 9f, InitialVelocityMin = Speed * 0.75f, InitialVelocityMax = Speed * 1.3f,
                Gravity = new Vector3(0f, -1.2f, 0f), ScaleMin = 0.6f, ScaleMax = 1.6f,
                TurbulenceEnabled = true, TurbulenceNoiseStrength = 1.6f, TurbulenceNoiseScale = 3.5f, TurbulenceInfluenceMin = 0.05f, TurbulenceInfluenceMax = 0.2f,
            };
            flakes = new GpuParticles3D
            {
                Name = "StormFlakes", Amount = Flakes, Lifetime = Life, Preprocess = Life, ProcessMaterial = fall,
                DrawPass1 = new QuadMesh { Size = new Vector2(0.04f, 0.36f), Material = look },
                // (each streak faces the camera, drawn out along the way it flies)
                TransformAlign = GpuParticles3D.TransformAlignEnum.ZBillboardYToVelocity,
                LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Emitting = false, AmountRatio = 0f,
                VisibilityAabb = new Aabb(new Vector3(-90, -60, -90), new Vector3(180, 120, 180)),
            };
            AddChild(flakes);
        }

        public void NewGame() => Reset();
        public void Load(JsonNode data) => Reset();

        void Reset()
        {
            Phase = StormPhase.None; phaseT = 0f; Strength = 0f; horse = null; asked = false;
            var p = world?.Player;
            if (p != null) { p.Hindered = 0f; if (p.Fainted) p.WakeUp(); }
        }

        public override void _ExitTree() { if (veil != null && IsInstanceValid(veil)) veil.QueueFree(); }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            clock += dt;
            if (veil == null && UiRoot.Instance != null)
            {
                veil = new StormVeil { Name = "StormVeil" };
                UiRoot.Instance.AddScreen(veil);
            }
            var p = world.Player;
            // (in an animal, Hopping/: the storm round the animal; it throws nobody down, the hop ends there instead)
            var at = p.Here;
            float here = Caves.Caverns.InHalls(at.X, at.Y, at.Z) ? 0f : WorldLayout.Storm(at.X, at.Z);   // (none of it gets down into the rock)
            bool play = world.Mode == GameMode.Play;
            bool sea = at.Z - WorldLayout.CoastZ(at.X) > 40f;

            switch (Phase)
            {
                case StormPhase.None:
                    // the first mist: a word of warning (not again for a while)
                    if (play && here > 0.1f && clock - warned > 50f)
                    {
                        warned = clock;
                        world.Toast(sea ? Loc.T("The mist closes in out here. Nobody swims further and comes back: turn round!")
                            : Loc.T("A storm is rising ahead: the world ends there. Nobody walks into it and comes back on their own feet!"));
                    }
                    if (play && here >= 0.999f && !p.Fainted && p.Spirit == null) Fall(at, sea);
                    break;
                case StormPhase.Falling:
                    phaseT += dt;
                    if (phaseT >= FallTime) Carry();
                    break;
                case StormPhase.Out:
                    phaseT += dt;
                    if (phaseT >= OutTime) { Phase = StormPhase.Waking; phaseT = 0f; }
                    break;
                case StormPhase.Waking:
                    phaseT += dt;
                    if (phaseT >= WakeTime * 0.45f && p.Fainted) Wake();
                    if (phaseT >= WakeTime) { Phase = StormPhase.None; phaseT = 0f; }
                    break;
            }

            // how thick it is around the player: follows the place (at once when they are carried away)
            float want = Force >= 0f ? Force : Phase is StormPhase.Out or StormPhase.Waking ? 0f : here;
            Strength = Phase == StormPhase.Out ? 0f : Mathf.Lerp(Strength, want, 1f - Mathf.Exp(-dt * 3.5f));
            if (Strength < 0.003f && want <= 0f) Strength = 0f;
            p.Hindered = Force >= 0f || Phase != StormPhase.None ? 0f : Mathf.SmoothStep(0.3f, 0.95f, here);
            world.Time.Mist = Strength;

            // the screen: a breath of white in the thick of it, all white going down and coming to
            float white = 0.22f * Mathf.SmoothStep(0.55f, 1f, Strength);
            if (Phase == StormPhase.Falling) white = Mathf.Max(white, Mathf.SmoothStep(0.25f, 0.9f, phaseT / FallTime));
            else if (Phase == StormPhase.Out) white = 1f;
            else if (Phase == StormPhase.Waking) white = 1f - Mathf.SmoothStep(0.05f, 0.7f, phaseT / WakeTime);
            if (veil != null) veil.White = white;

            Blow(at);
        }

        /// <summary>The snow on the wind: out of the storm, across the camera.</summary>
        void Blow(Vector3 at)
        {
            var cam = world.Cam?.Camera;
            if (cam == null || flakes == null) return;
            flakes.Emitting = Strength > 0.04f;
            if (!flakes.Emitting) return;
            flakes.AmountRatio = Mathf.Clamp(Mathf.SmoothStep(0.04f, 0.8f, Strength), 0.03f, 1f);
            var wind2 = WorldLayout.StormWind(at.X, at.Z);
            var wind = new Vector3(wind2.X, 0f, wind2.Z);
            // gusts: the wind swings a little and comes harder and softer
            float gust = 0.8f + 0.35f * Mathf.Sin(clock * 0.9f) + 0.15f * Mathf.Sin(clock * 2.3f + 1f);
            wind = wind.Rotated(Vector3.Up, 0.3f * Mathf.Sin(clock * 0.37f));
            fall.Direction = new Vector3(wind.X, -0.12f, wind.Z);
            fall.InitialVelocityMin = Speed * 0.75f * gust; fall.InitialVelocityMax = Speed * 1.3f * gust;
            // the box they start in: round the camera, pushed up the wind so they fly through what it sees
            flakes.GlobalPosition = cam.GlobalPosition - wind * (Speed * Life * 0.42f) + Vector3.Up * 2.5f;
            float night = world.Time.Night;
            look.AlbedoColor = new Color(Mathf.Lerp(1f, 0.55f, night), Mathf.Lerp(1f, 0.62f, night), Mathf.Lerp(1f, 0.8f, night), 0.85f);
        }

        /// <summary>The storm throws the player down (off their horse first; whatever they lead on a rope runs off).</summary>
        void Fall(Vector3 at, bool sea)
        {
            var p = world.Player;
            horse = p.Riding as Horse;
            if (horse != null) world.Feature<HorsesFeature>()?.Dismount();
            // out of a rowboat into the water, and the boat drifts back to its mooring (Boats/BoatsFeature.cs)
            if (p.Riding is Boat) { boatHome = world.Feature<BoatsFeature>()?.Lost(); sea = true; }
            if (p.Riding is Carriages.Carriage) world.Feature<Carriages.CarriagesFeature>()?.GetOut();
            if (p.Riding != null) return;
            if (world.Feature<HerdingFeature>() is HerdingFeature herding)
                foreach (var a in herding.Led.ToList()) herding.Release(a, slipped: true, quiet: true);
            fellAt = at; fellAtSea = sea;
            p.Faint();
            Phase = StormPhase.Falling; phaseT = 0f;
        }

        /// <summary>Why they cannot be carried to a town just now (Loc text); null: they can.</summary>
        public string RescueProblem()
        {
            var p = world.Player;
            if (Phase != StormPhase.None || p.Fainted || world.Feature<Caves.CavesFeature>() is { FallPhase: not Caves.CaveFallPhase.None }) return Loc.T("You are being carried already.");
            if (world.Mode != GameMode.Play) return Loc.T("Finish what you are building first.");
            if (p.Spirit != null) return Loc.T("Get back into your own body first.");
            if (p.Carried != null || p.Riding is not (null or Horse or Boat or Carriages.Carriage)) return Loc.T("Get off first.");
            return null;
        }

        /// <summary>Stuck somewhere: they close their eyes and wake up in the nearest town, as after the storm. False when it cannot be now.</summary>
        public bool Rescue()
        {
            if (RescueProblem() != null) return false;
            var at = world.Player.Here;
            Fall(at, false);
            if (Phase != StormPhase.Falling) return false;
            asked = true;
            return true;
        }

        /// <summary>Somebody carries them to the nearest town: they lie on its plaza, the storm far away.</summary>
        void Carry()
        {
            var p = world.Player;
            var town = WorldLayout.NearestTown(new P2(fellAt.X, fellAt.Z)) ?? WorldLayout.Hearthwick;
            CarriedTo = town;
            var (spot, facing) = WakeSpot(town);
            p.Teleport(spot, facing);
            p.Rest();
            p.Hindered = 0f;
            world.Cam.Yaw = facing + Mathf.Pi * 0.8f;
            world.Cam.Pitch = 0.5f;
            world.Cam.Snap();
            flakes.Restart();
            flakes.Emitting = false;
            Phase = StormPhase.Out; phaseT = 0f;
        }

        /// <summary>They come to: up on their feet, told where they are, their horse on its way, a line in the journal.</summary>
        void Wake()
        {
            var p = world.Player;
            p.WakeUp();
            string town = CarriedTo?.Name ?? Loc.T("town");
            world.Toast(asked ? Loc.F("You wake up in {0}. Somebody saw that you were stuck and carried you here.", town)
                : fellAtSea ? Loc.F("You wake up in {0}. Somebody pulled you out of the sea and carried you here.", town)
                : Loc.F("You wake up in {0}. Somebody found you in the storm and carried you here.", town));
            if (horse != null) world.Feature<HorsesFeature>()?.Bring(horse);
            horse = null;
            if (boatHome != null) world.Toast(Loc.F("Your boat drifted back to its mooring by {0}.", Loc.T(boatHome.Near ?? Loc.N("the water"))));
            boatHome = null;
            if (!asked) world.Feature<JournalFeature>()?.Deed(fellAtSea ? "adrift" : "storm");
            asked = false;
        }

        /// <summary>Where on a town's plaza to lay somebody down: a spot on it with room all round (nobody is laid under
        /// a market stall or against a bench), off its middle, and the way they face (their head lies away from the
        /// middle).</summary>
        (Vector3 At, float Facing) WakeSpot(Town town)
        {
            var space = GetWorld3D().DirectSpaceState;
            bool Clear(Vector3 q, float room)
            {
                // (level ground under all of it: the plaza's benches, stalls and lamps are on the ground's own layer, so
                // the shape below stands a hand above the ground and must not touch that)
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.Tau / 8f;
                    if (Mathf.Abs(world.Terrain.OnGround(q.X + Mathf.Cos(a) * room, q.Z + Mathf.Sin(a) * room).Y - q.Y) > 0.12f) return false;
                }
                var query = new PhysicsShapeQueryParameters3D
                {
                    Shape = new CylinderShape3D { Radius = room, Height = 1.5f }, Transform = new Transform3D(Basis.Identity, q + Vector3.Up * 0.95f),
                    CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerCreature, Margin = 0.02f,
                };
                return space.IntersectShape(query, 1).Count == 0;
            }
            var rnd = new Random(town.Seed * 31 + (int)(clock * 10f));
            float a0 = (float)rnd.NextDouble() * Mathf.Tau;
            // (with room to spare first, then with just enough for somebody lying down)
            foreach (float room in new[] { 2.2f, 1.5f, 1.0f })
                foreach (float share in new[] { 0.55f, 0.75f, 0.35f, 0.9f })
                    for (int i = 0; i < 16; i++)
                    {
                        float a = a0 + i * Mathf.Tau / 16f, r = town.PlazaRadius * share;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        var q = world.Terrain.OnGround(town.Center.X + dir.X * r, town.Center.Z + dir.Z * r);
                        if (!float.IsNaN(world.Terrain.WaterAt(q.X, q.Z))) continue;
                        // (the middle of somebody lying there: the head lies a body's length behind the feet)
                        var mid = world.Terrain.OnGround(q.X + dir.X * 0.6f, q.Z + dir.Z * 0.6f);
                        if (!Clear(mid, room)) continue;
                        // (facing the middle: yaw y faces (-sin y, -cos y))
                        return (q + Vector3.Up * 0.1f, Mathf.Atan2(dir.X, dir.Z));
                    }
            var c = world.Terrain.OnGround(town.Center.X + town.PlazaRadius * 0.6f, town.Center.Z);
            return (c + Vector3.Up * 0.1f, Mathf.Pi * 0.5f);
        }

        /// <summary>The nearest place where the storm is about this thick, looking from (x, z) on rings out to `radius`
        /// (at sea: only out in the water; on land: only on dry ground).</summary>
        public static bool Find(Heightfield hf, float x, float z, float strength, bool sea, float radius, out P2 at)
        {
            for (float r = 0f; r <= radius; r += 6f)
            {
                int n = Math.Max(1, (int)(Mathf.Tau * r / 6f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n, qx = x + Mathf.Cos(a) * r, qz = z + Mathf.Sin(a) * r;
                    if (!WorldLayout.Inside(qx, qz, WorldLayout.EdgeMargin + 2f)) continue;
                    float s = WorldLayout.Storm(qx, qz);
                    if (MathF.Abs(s - strength) > 0.04f) continue;
                    bool wet = !float.IsNaN(hf.WaterAt(qx, qz));
                    if (wet != sea || (!sea && hf.Steepness(qx, qz) > 30f)) continue;
                    at = new P2(qx, qz);
                    return true;
                }
            }
            at = default;
            return false;
        }

        /// <summary>Carried to the nearest town, for whoever is stuck; an agent only when its body shows that it is (Agents/StuckWatch.cs).</summary>
        async System.Threading.Tasks.Task<McpToolResult> Respawn(McpCtx c)
        {
            var w = c.W;
            var p = w.Player;
            if (RescueProblem() is string why) throw new McpToolException(why);
            var town = WorldLayout.NearestTown(new P2(p.Here.X, p.Here.Z)) ?? WorldLayout.Hearthwick;
            var agent = Agents.AgentMode.Fair ? w.Feature<Agents.AgentFeature>() : null;
            if (agent != null)
            {
                const string For = "respawn is only for who cannot get out of a place, never a way to travel: ";
                if (agent.Stuck.NotStuck() is string not) throw new McpToolException(For + not);
                // (the last word: the way to that very town)
                agent.Nav.Go(() => w.Terrain.OnGround(town.Center.X, town.Center.Z), town.PlazaRadius, Agents.Pace.Run, town.Name);
                ulong t0 = Godot.Time.GetTicksMsec();
                bool away = false;
                while (!away && agent.Nav.Busy && Godot.Time.GetTicksMsec() - t0 < 20000) { await c.Frames(1); away = agent.Stuck.Away(p); }
                if (away || agent.Nav.State == Agents.NavState.Arrived)
                {
                    agent.Stuck.Free(p);
                    throw new McpToolException(For + $"you can walk: you are on your way to {town.Name} now (walk_to with no arguments waits, stop stops)");
                }
                agent.Nav.Stop("carried off");
                if (RescueProblem() is string now) throw new McpToolException(now);
            }
            var was = p.Here;
            if (!Rescue()) throw new McpToolException("not now");
            if (agent != null)
            {
                agent.Stuck.Carried();
                GD.Print($"[agent] stuck at ({was.X:0.0}, {was.Y:0.0}, {was.Z:0.0}): carried to {town.Name}");
            }
            await c.WaitUntil(() => Phase == StormPhase.None && !p.Fainted, 20, "waking up");
            return McpToolResult.Json(new JsonObject { ["woke_up_in"] = CarriedTo?.Name, ["was_at"] = McpCtx.V3(was), ["position"] = McpCtx.V3(p.GlobalPosition) });
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("respawn", "For a player who is stuck and cannot get out by themselves: they close their eyes and wake up on the plaza of the nearest town " +
                "with all they have (the horse they ride is brought after them, a boat drifts back to its mooring). A last resort, never a way to travel: for an " +
                "agent it only works after minutes in the same place with every way out tried, and once a day at most; it says what is missing.",
                S.Object(), async (c, a) => await Respawn(c), mutates: true, timeout: 60);
            r.Add("storm_state", "The storm at the world's end: how thick it is where the player is (here, 0..1; 1 throws them down), " +
                "what is shown (strength), the phase (None, Falling, Out, Waking), which way the wind blows out of it, the town they would " +
                "wake up in. force: 0..1 shows it that thick wherever the player is (nobody falls), -1 gives it back to the place. " +
                "go: 'land' or 'sea' stands (or floats) the player at the nearest place where the storm begins (strength, default 0.05), " +
                "facing into it with the camera behind: then input_hold move_forward walks (swims) in until it throws them down.", S.Object(
                    ("force", S.Num("The storm shown (0..1), or -1.", -1, 1)),
                    ("go", S.Str("land | sea: go to where the storm begins.")),
                    ("strength", S.Num("With go: how thick the storm is where to stand (default 0.05).", 0, 1)),
                    ("faint", S.Bool("Throws the player down right here, as the storm does: they wake up in the nearest town."))), async (c, a) =>
                {
                    var w = c.W;
                    var hf = w.Terrain.HF;
                    if (a.Has("force")) Force = (float)a.Num("force", -1);
                    var p = w.Player;
                    string go = a.Str("go", "");
                    if (go is "land" or "sea")
                    {
                        var g0 = p.GlobalPosition;
                        if (!Find(hf, g0.X, g0.Z, (float)a.Num("strength", 0.05), go == "sea", 2400f, out var to))
                            return McpToolResult.Json(new JsonObject { ["found"] = false });
                        var wind = WorldLayout.StormWind(to.X, to.Z);
                        float yaw = Mathf.Atan2(wind.X, wind.Z);   // facing against the wind: into the storm
                        var ground = w.Terrain.OnGround(to.X, to.Z);
                        if (go == "sea") ground.Y = hf.WaterAt(to.X, to.Z) - PlayerCharacter.FloatDepth;
                        p.Teleport(ground + Vector3.Up * 0.1f, yaw);
                        p.Rest();
                        w.Cam.Yaw = yaw;
                        w.Cam.Snap();
                        await c.Frames(3);
                    }
                    if (a.Bool("faint", false) && Phase == StormPhase.None && !p.Fainted)
                    {
                        var here = (p.Riding ?? (Node3D)p).GlobalPosition;
                        Fall(here, !float.IsNaN(hf.WaterAt(here.X, here.Z)));
                    }
                    var g = (p.Riding ?? (Node3D)p).GlobalPosition;
                    var blow = WorldLayout.StormWind(g.X, g.Z);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["here"] = Math.Round(WorldLayout.Storm(g.X, g.Z), 3), ["strength"] = Math.Round(Strength, 3), ["forced"] = Force >= 0f,
                        ["lost"] = WorldLayout.Lost(g.X, g.Z), ["phase"] = Phase.ToString(), ["fainted"] = p.Fainted, ["down"] = Math.Round(p.Down, 2),
                        ["hindered"] = Math.Round(p.Hindered, 2), ["edge_distance"] = Math.Round(WorldLayout.EdgeDist(g.X, g.Z), 1),
                        ["off_coast"] = Math.Round(g.Z - WorldLayout.CoastZ(g.X), 1), ["wind"] = new JsonArray(Math.Round(blow.X, 2), Math.Round(blow.Z, 2)),
                        ["nearest_town"] = WorldLayout.NearestTown(new P2(g.X, g.Z))?.Name, ["carried_to"] = CarriedTo?.Name,
                        ["position"] = McpCtx.V3(g), ["region"] = WorldLayout.RegionAt(new P2(g.X, g.Z)),
                    });
                }, mutates: true);
        }
    }

    /// <summary>The white the storm puts over the screen (or another colour: the dark of a fall in a cave).</summary>
    public sealed partial class StormVeil : ColorRect
    {
        public float White;
        public Color Tint = new(0.95f, 0.97f, 1f);

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Color = new Color(Tint, 0f);
        }

        public override void _Process(double delta)
        {
            Visible = White > 0.004f;
            if (Visible) Color = new Color(Tint, Mathf.Clamp(White, 0f, 1f));
        }
    }
}
