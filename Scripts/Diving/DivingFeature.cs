// Diving, the part around the player's own code (Player/PlayerCharacter.Dive.cs: going under, swimming there, the
// breath): what the world looks like from under the water, the ring that shows the breath held, the bubbles divers
// breathe out, and what happens to one who runs out of air: the dark closes in, they go limp, and they come to on the
// nearest beach (World/Beach.cs), something having pulled them ashore. Deeds `deep_dive` and `washed_up`.
//
// Under the water (the camera, not the player: a diver's camera may still be above the surface): DayNight.Submerged
// turns the light teal and dim with the depth and closes the water in, the global hw_sea (the surface's height, how
// strong, whether a mermaid looks) has the terrain and toon shaders ripple light over what lies under it (Shaders/caustics.gdshaderinc), and the
// water's underside (water.gdshader, !FRONT_FACING) shows the sky overhead. Nothing here is sent or saved: remote divers
// dive in their rigs from their water line and speeds, and breathe their bubbles out here.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Characters;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Diving
{
    public enum DrownPhase { None, Fading, Out, Waking }

    [GameFeature("diving", 335)]
    public sealed partial class DivingFeature : Node3D, IGameFeature
    {
        /// <summary>Going limp takes this long, then the screen stays dark, then coming to takes this long.</summary>
        const float FadeTime = 3.2f, OutTime = 1.2f, WakeTime = 3.4f;
        /// <summary>A dive this deep (metres) is a deed.</summary>
        public const float DeepDive = 20f;
        /// <summary>How far down the camera may look up at a diver (the follow camera's pitch), and its usual limit.</summary>
        const float DiveLowPitch = -1.1f, LowPitch = -0.35f;

        GameWorld world;
        StormVeil veil;
        AirWheel wheel;
        Bubbles bubbles;
        float phaseT;
        public DrownPhase Phase { get; private set; }
        /// <summary>Where the player was last laid down (for the tools).</summary>
        public Vector3? WashedUpAt { get; private set; }
        /// <summary>The deepest the player has been this dive.</summary>
        public float Deepest { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            bubbles = new Bubbles { Name = "Bubbles" };
            AddChild(bubbles);
        }

        /// <summary>Bubbles all round someone under water.</summary>
        public void Fizz(Vector3 at, int n)
        {
            float water = world.Terrain.WaterAt(at.X, at.Z);
            if (!float.IsNaN(water)) bubbles.Cloud(at, water, n);
        }

        public void NewGame() => Reset();
        public void Load(JsonNode data) => Reset();

        void Reset()
        {
            bool down = Phase != DrownPhase.None;
            Phase = DrownPhase.None; phaseT = 0f;
            var p = world?.Player;
            if (p != null) { p.FillAir(); if (p.Fainted && down) p.WakeUp(); }
        }

        public override void _ExitTree()
        {
            if (veil != null && IsInstanceValid(veil)) veil.QueueFree();
            if (wheel != null && IsInstanceValid(wheel)) wheel.QueueFree();
        }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (veil == null && UiRoot.Instance != null)
            {
                veil = new StormVeil { Name = "DrownVeil", Tint = new Color(0.01f, 0.05f, 0.09f) };
                UiRoot.Instance.AddScreen(veil);
                wheel = new AirWheel { Name = "AirWheel", World = world };
                UiRoot.Instance.AddScreen(wheel);
            }
            var p = world.Player;
            Look(dt);

            if (p.Diving) Deepest = Math.Max(Deepest, p.DiveDepth);
            else if (!p.Swimming) Deepest = 0f;
            if (p.Diving && p.DiveDepth >= DeepDive) world.Feature<JournalFeature>()?.Deed("deep_dive");

            switch (Phase)
            {
                case DrownPhase.None:
                    if (world.Mode == GameMode.Play && p.Diving && p.Air <= 0f && !p.Fainted) Fade();
                    break;
                case DrownPhase.Fading:
                    phaseT += dt;
                    if (phaseT >= FadeTime) Carry();
                    break;
                case DrownPhase.Out:
                    phaseT += dt;
                    if (phaseT >= OutTime) { Phase = DrownPhase.Waking; phaseT = 0f; }
                    break;
                case DrownPhase.Waking:
                    phaseT += dt;
                    if (phaseT >= WakeTime * 0.45f && p.Fainted) Wake();
                    if (phaseT >= WakeTime) { Phase = DrownPhase.None; phaseT = 0f; }
                    break;
            }

            // the screen: darkening at the edge of the breath, all dark going limp and coming to
            float dark = p.HoldingBreath ? 0.35f * Mathf.SmoothStep(0.12f, 0f, p.Air) : 0f;
            if (Phase == DrownPhase.Fading) dark = Mathf.Max(dark, Mathf.SmoothStep(0.1f, 0.85f, phaseT / FadeTime));
            else if (Phase == DrownPhase.Out) dark = 1f;
            else if (Phase == DrownPhase.Waking) dark = 1f - Mathf.SmoothStep(0.05f, 0.7f, phaseT / WakeTime);
            if (veil != null) veil.White = dark;

            bubbles.Step(dt, world);
        }

        /// <summary>Under the water or not, as the camera is: the light, the fog, the caustics, how far down it looks.</summary>
        void Look(float dt)
        {
            var cam = world.Cam?.Camera;
            if (cam == null) return;
            var c = cam.GlobalPosition;
            float water = world.Terrain.WaterAt(c.X, c.Z);
            bool under = !float.IsNaN(water) && c.Y < water - 0.02f;
            float depth = under ? water - c.Y : 0f;
            // marking out a plot on the seabed, or building there: the camera hangs high over it, often out of the water, so
            // the surface is taken away and the water is clear
            bool building = SeabedView(out float level);
            if (building) { under = true; water = level; depth = Math.Clamp(water - c.Y, 2f, 10f); }
            world.Terrain.ShowSea(!building);
            world.Time.SeaClear = building ? 1f : 0f;
            // (in and out at once: the surface is a hard line)
            world.Time.Submerged = under ? 1f : 0f;
            world.Time.SubmergedDepth = depth;
            RenderingServer.GlobalShaderParameterSet(Names.Of("hw_sea"), new Vector4(under ? water : -1000f, building ? 0.4f : under ? 1f : 0f, building ? 1f : world.Time.SeaEyes,
                building ? 0f : Mathf.SmoothStep(0.6f, 0.95f, world.Time.Weather.Cover)));
            if (under) world.Terrain.Underside(world.Time.WaterColor);

            bool diving = world.Player.Diving;
            world.Cam.LowPitch = diving ? DiveLowPitch : LowPitch;
            if (!diving && world.Cam.Pitch < LowPitch) world.Cam.Pitch = Mathf.MoveToward(world.Cam.Pitch, LowPitch, dt * 2.5f);
        }

        /// <summary>Is the builder's camera over deep sea: a mermaid marking out a plot, or anyone building on a lot down there?</summary>
        bool SeabedView(out float level)
        {
            level = 0f;
            bool plot = world.Mode == GameMode.Plot && world.Player.Mermaid, build = world.Mode == GameMode.Build && world.Feature<LotsFeature>()?.Build.Lot?.Sea == true;
            if (!plot && !build) return false;
            var at = world.Cam.OrbitCenter + new Vector3(world.Cam.OrbitPan.X, 0f, world.Cam.OrbitPan.Y);
            level = world.Terrain.WaterAt(at.X, at.Z);
            return !float.IsNaN(level) && (build || level - world.Terrain.HeightAt(at.X, at.Z) > 3f) && WorldLayout.CoastDist(at.X, at.Z) < 0f;
        }

        /// <summary>Out of air: the dark closes in and they go limp (they float up slowly, Player/PlayerCharacter.Faint.cs).</summary>
        void Fade()
        {
            var p = world.Player;
            if (world.Feature<HerdingFeature>() is HerdingFeature herding)
                foreach (var a in herding.Led.ToList()) herding.Release(a, slipped: true, quiet: true);
            p.Faint();
            Phase = DrownPhase.Fading; phaseT = 0f;
        }

        /// <summary>Something pulls them ashore: they lie on the nearest beach, facing the water.</summary>
        void Carry()
        {
            var p = world.Player;
            var at = p.GlobalPosition;
            var (spot, facing) = BeachSpot(new P2(at.X, at.Z));
            WashedUpAt = spot;
            p.Teleport(spot, facing);
            p.Rest();
            world.Cam.Yaw = facing + Mathf.Pi * 0.8f;
            world.Cam.Pitch = 0.5f;
            world.Cam.Snap();
            Phase = DrownPhase.Out; phaseT = 0f;
        }

        void Wake()
        {
            world.Player.WakeUp();
            world.Toast(Loc.T("You wake up on the beach, coughing. Something pulled you out of the deep... but nobody is around."));
            world.Feature<JournalFeature>()?.Deed("washed_up");
        }

        /// <summary>The nearest beach spot with room to lie on (nothing standing there), and the way to face the water.</summary>
        (Vector3 At, float Facing) BeachSpot(P2 from)
        {
            var hf = world.Terrain.HF;
            var space = GetWorld3D().DirectSpaceState;
            int tried = 0;
            foreach (var q in Beach.Near(hf, from))
            {
                var g = world.Terrain.OnGround(q.X, q.Z);
                var query = new PhysicsShapeQueryParameters3D
                {
                    Shape = new CylinderShape3D { Radius = 1.1f, Height = 1.5f }, Transform = new Transform3D(Basis.Identity, g + Vector3.Up * 0.95f),
                    CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerCreature, Margin = 0.02f,
                };
                if (space.IntersectShape(query, 1).Count == 0) return (g + Vector3.Up * 0.1f, Beach.FacingWater(hf, q));
                if (++tried > 80) break;
            }
            return (world.SpawnPoint(), 0f);
        }

        /// <summary>Where to float for a look at the sea floor: off the coast at x, on the shelf, out over the deep or at the
        /// trench's head.</summary>
        static P2 SeaSpot(string where, float x)
        {
            if (where == "trench") x = WorldLayout.TrenchX;
            float coast = WorldLayout.CoastZ(x);
            float lip = WorldLayout.DropOff(x, coast + 60f);
            float off = where switch
            {
                "shelf" => (WorldLayout.ShallowsOut + lip) * 0.5f,
                "trench" => lip + 45f,
                _ => lip + 70f,
            };
            return new P2(x, coast + off);
        }

        /// <summary>What dive_state answers.</summary>
        JsonObject State(GameWorld w)
        {
            var p = w.Player;
            var g = p.GlobalPosition;
            float water = w.Terrain.WaterAt(g.X, g.Z);
            var cam = w.Cam.Camera.GlobalPosition;
            return new JsonObject
            {
                ["diving"] = p.Diving, ["swimming"] = p.Swimming, ["deep_here"] = p.DeepHere, ["depth"] = Math.Round(p.DiveDepth, 2),
                ["deepest"] = Math.Round(Deepest, 1), ["air"] = Math.Round(p.Air, 3), ["air_seconds"] = Math.Round(p.Air * PlayerCharacter.AirTime * (1f + p.Fed(Cooking.Model.Boost.Breath)), 1),
                ["holding_breath"] = p.HoldingBreath, ["bottom"] = float.IsNaN(water) ? null : Math.Round(water - w.Terrain.HeightAt(g), 2),
                ["camera_under"] = w.Time.Submerged > 0f, ["camera_depth"] = Math.Round(w.Time.SubmergedDepth, 2),
                ["phase"] = Phase.ToString(), ["fainted"] = p.Fainted, ["washed_up_at"] = WashedUpAt is Vector3 u ? McpCtx.V3(u) : null,
                ["sea_floor"] = WorldLayout.SeaFloorAt(g.X).ToString(), ["off_coast"] = Math.Round(g.Z - WorldLayout.CoastZ(g.X), 1),
                ["drop_off"] = Math.Round(WorldLayout.DropOff(g.X, g.Z), 1), ["trench_x"] = Math.Round(WorldLayout.TrenchX, 1),
                ["position"] = McpCtx.V3(g), ["camera"] = McpCtx.V3(cam), ["camera_pitch"] = Math.Round(w.Cam.Pitch, 2),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("dive_state", "Diving: whether the player is under water (diving) or afloat where they could dive (deep_here: Ctrl " +
                "takes them under), how deep they are, their breath (air 0..1, holding_breath), the water's depth under them (bottom), " +
                "whether the camera is under the water, the phase of running out of air (None, Fading, Out, Waking; they wake up on " +
                "the nearest beach), and the sea floor here (its kind along the coast, how far off the coast the drop-off is, the " +
                "trench's x). Under water: input_hold move_forward swims where the camera looks, jump rises, walk sinks, sprint is " +
                "quicker.", S.Object(), (c, a) => McpToolResult.Json(State(c.W)));

            r.Add("dive", "Diving. go: 'shelf', 'deep' or 'trench' floats the player off the coast (at x, default theirs; the trench " +
                "has its own x) over the shelf, out over the deep past the drop-off, or at the head of the trench, facing out to sea. " +
                "to_depth: dives (holding walk) down to that many metres under the surface, or until the bottom (at most 30 s). " +
                "air: 0..1 sets the breath held. Answers as dive_state.", S.Object(
                    ("go", S.Str("shelf | deep | trench")), ("x", S.Num("World x to go out from (default: the player's).")),
                    ("to_depth", S.Num("Dive down to this depth (metres).", 0, 120)),
                    ("air", S.Num("Set the breath held (0..1).", 0, 1))), async (c, a) =>
                {
                    var w = c.W;
                    var p = w.Player;
                    string go = a.Str("go", "");
                    if (go is "shelf" or "deep" or "trench")
                    {
                        var q = SeaSpot(go, (float)a.Num("x", p.GlobalPosition.X));
                        float water = w.Terrain.WaterAt(q.X, q.Z);
                        if (float.IsNaN(water)) throw new McpToolException($"no water at ({q.X:0}, {q.Z:0})");
                        p.Teleport(new Vector3(q.X, water - PlayerCharacter.FloatDepth, q.Z), Mathf.Pi);
                        p.Rest();
                        w.Cam.Yaw = Mathf.Pi;
                        w.Cam.Pitch = 0.3f;
                        w.Cam.Snap();
                        await c.Frames(4);
                    }
                    if (a.Has("air")) p.SetAir((float)a.Num("air", 1));
                    if (a.Has("to_depth"))
                    {
                        float want = (float)a.Num("to_depth", 5);
                        ulong end = Time.GetTicksMsec() + 30000;
                        float last = -1f, stuck = 0f;
                        while (Time.GetTicksMsec() < end)
                        {
                            if (p.Diving && p.DiveDepth >= want) break;
                            if (!p.Swimming && !p.Diving) break;
                            GameInput.Hold(GameInput.Walk, 0.2);
                            await c.Frames(1);
                            // (on the bottom: no deeper)
                            if (p.Diving) { stuck = Mathf.Abs(p.DiveDepth - last) < 0.002f ? stuck + 1f : 0f; last = p.DiveDepth; }
                            if (stuck > 30f) break;
                        }
                        GameInput.ReleaseHeld();
                    }
                    return McpToolResult.Json(State(w));
                }, mutates: true);
        }
    }

    /// <summary>The diver's breath, drawn as a ring beside them: blue, amber when little is left, throbbing red at the end.</summary>
    public sealed partial class AirWheel : Control
    {
        public GameWorld World;
        float shown, level = 1f;

        static readonly Color Back = new(0.05f, 0.1f, 0.16f, 0.6f), Rim = new(0.92f, 0.98f, 1f, 0.9f);
        static readonly Color Full = new(0.45f, 0.8f, 0.98f), Low = new(0.96f, 0.67f, 0.22f), Out = new(0.92f, 0.33f, 0.24f);

        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; }

        public override void _Process(double delta)
        {
            var p = World?.Player;
            bool want = p != null && World.Mode == GameMode.Play && !p.Fainted && (p.HoldingBreath || p.Air < 0.995f);
            shown = Mathf.MoveToward(shown, want ? 1f : 0f, (float)delta * (want ? 8f : 2.5f));
            if (p != null) level = Mathf.Lerp(level, p.Air, 1f - Mathf.Exp(-(float)delta * 18f));
            Visible = shown > 0.01f;
            if (Visible) QueueRedraw();
        }

        public override void _Draw()
        {
            var p = World?.Player;
            var cam = World?.Cam?.Camera;
            if (p == null || cam == null) return;
            var head = p.GlobalPosition + Vector3.Up * (1.2f * p.Rig.Scale.Y);
            if (cam.IsPositionBehind(head)) return;
            float dist = cam.GlobalPosition.DistanceTo(head);
            var c = cam.UnprojectPosition(head) + new Vector2(Mathf.Clamp(420f / Mathf.Max(dist, 1f), 34f, 96f), -4f);
            float r = 17f, a = shown;
            bool last = level < 0.12f;
            float throb = last ? 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 9f) : 1f;
            var col = last ? Out : level < 0.3f ? Low : Full;
            DrawArc(c, r, 0f, Mathf.Tau, 40, new Color(Back, Back.A * a), 10f, true);
            if (level > 0.004f)
                DrawArc(c, r, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * level, Math.Max(4, (int)(40 * level)), new Color(col, a * throb), 6.5f, true);
            DrawArc(c, r + 5.6f, 0f, Mathf.Tau, 40, new Color(Rim, Rim.A * a * 0.55f), 1.2f, true);
            // a bubble in the middle
            DrawArc(c + new Vector2(-1.5f, 1.5f), 4.2f, 0f, Mathf.Tau, 16, new Color(Rim, a * 0.8f), 1.4f, true);
            DrawArc(c + new Vector2(-2.6f, 0.4f), 1.6f, Mathf.Pi, Mathf.Pi * 1.5f, 6, new Color(Rim, a * 0.8f), 1.1f, true);
        }
    }

    /// <summary>The bubbles divers breathe out: a puff every few breaths from the mouth, rising and wobbling to the surface.
    /// Every diver in sight (the player and the remote players) breathes them out here.</summary>
    public sealed partial class Bubbles : MultiMeshInstance3D
    {
        const int Max = 320;
        /// <summary>Only divers this near the camera breathe bubbles.</summary>
        const float Near = 60f;

        struct Bubble { public Vector3 At; public float R, Top, Phase, Rise; }
        readonly List<Bubble> live = new();
        readonly Dictionary<CharacterRig, float> breath = new();
        readonly Random rnd = new(1207);
        float clock;

        public override void _Ready()
        {
            var mat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.85f, 0.97f, 1f, 0.55f), Rim = 1f, RimEnabled = false,
            };
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, InstanceCount = Max, VisibleInstanceCount = 0,
                Mesh = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 8, Rings = 4, Material = mat },
            };
            CastShadow = ShadowCastingSetting.Off;
            TopLevel = true;
        }

        public void Step(float dt, GameWorld world)
        {
            clock += dt;
            var cam = world.Cam?.Camera;
            if (cam == null || Multimesh == null) return;
            var eye = cam.GlobalPosition;
            Breathe(world.Player.Rig, world.Player.Diving && !world.Player.Fainted, dt, world, eye);
            foreach (var o in SharedWorld.Others)
                if (o.Present && o.Rig != null) { Breathe(o.Rig, o.Rig.Diving > 0.5f, dt, world, eye); Trail(o.Rig, dt, world, eye); }
            Trail(world.Player.Rig, dt, world, eye);

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.Phase += dt * 7f;
                b.At += new Vector3(Mathf.Sin(b.Phase) * 0.12f, b.Rise, Mathf.Cos(b.Phase * 0.8f) * 0.12f) * dt;
                b.R *= 1f + dt * 0.04f;   // (they swell a little as they rise)
                if (b.At.Y >= b.Top) { live.RemoveAt(i); continue; }
                live[i] = b;
            }
            int n = Math.Min(live.Count, Max);
            for (int i = 0; i < n; i++)
            {
                var b = live[i];
                // (a little flattened, wobbling)
                var basis = Basis.FromScale(new Vector3(b.R * (1f + 0.15f * Mathf.Sin(b.Phase * 2f)), b.R * 0.8f, b.R));
                Multimesh.SetInstanceTransform(i, new Transform3D(basis, b.At));
            }
            Multimesh.VisibleInstanceCount = n;
        }

        /// <summary>A diver breathes out now and then: a puff of bubbles from the mouth, and a stray one between.</summary>
        void Breathe(CharacterRig rig, bool diving, float dt, GameWorld world, Vector3 eye)
        {
            if (!diving || !IsInstanceValid(rig)) { breath.Remove(rig); return; }
            var mouth = rig.MouthPosition;
            if (mouth.DistanceSquaredTo(eye) > Near * Near) return;
            float water = world.Terrain.WaterAt(mouth.X, mouth.Z);
            if (float.IsNaN(water) || mouth.Y > water - 0.1f) return;
            breath.TryGetValue(rig, out float t);
            t -= dt;
            if (t <= 0f)
            {
                int puff = 4 + rnd.Next(5);
                for (int k = 0; k < puff; k++) Add(mouth, water, 0.025f + 0.035f * (float)rnd.NextDouble());
                t = 2.2f + (float)rnd.NextDouble() * 1.6f;
            }
            else if (rnd.NextDouble() < dt * 0.8) Add(mouth, water, 0.015f + 0.015f * (float)rnd.NextDouble());
            breath[rig] = t;
        }

        /// <summary>A mermaid racing leaves a string of bubbles behind her fluke.</summary>
        void Trail(CharacterRig rig, float dt, GameWorld world, Vector3 eye)
        {
            if (!IsInstanceValid(rig) || !rig.Mermaid || rig.Diving < 0.5f || rig.Speed < 5.5f) return;
            var at = rig.FootPosition(0);
            if (at.DistanceSquaredTo(eye) > Near * Near || rnd.NextDouble() > dt * 16f) return;
            float water = world.Terrain.WaterAt(at.X, at.Z);
            if (!float.IsNaN(water) && at.Y < water - 0.1f) Add(at, water, 0.018f + 0.02f * (float)rnd.NextDouble());
        }

        /// <summary>A cloud of bubbles round someone under water (turning into a mermaid and back).</summary>
        public void Cloud(Vector3 at, float top, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float a = k * 2.39996f, r = 0.2f + 0.35f * (float)rnd.NextDouble();
                var p = at + new Vector3(Mathf.Cos(a) * r, 1.5f * (float)rnd.NextDouble(), Mathf.Sin(a) * r);
                if (p.Y < top - 0.1f) Add(p, top, 0.02f + 0.04f * (float)rnd.NextDouble());
            }
        }

        void Add(Vector3 at, float top, float r)
        {
            if (live.Count >= Max) live.RemoveAt(0);
            var j = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.08f;
            live.Add(new Bubble { At = at + j, R = r, Top = top - 0.02f, Phase = (float)rnd.NextDouble() * Mathf.Tau, Rise = 0.7f + r * 12f });
        }
    }
}
