// The glider (a medieval hang glider of canvas and lashed poles, GliderMeshes.cs), around the player's own flying
// (Player/PlayerCharacter.Glide.cs; the numbers in Model/Glider.cs): a glider and a harness for whoever is in the glide
// pose, the player and everyone else alike (a remote player's comes with their pose, PlayerState.Pose = RigPose.Glide,
// and nothing else is sent), swinging up and spreading its wings over the pilot when it opens and folding away behind
// them when it comes down; the camera standing back while one flies; the warm air over
// the campfires (LiftAt); the journal's deeds; and the tools to fly it from outside (glide, game_state.glide).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Campfire;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Paragliding.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Paragliding
{
    [GameFeature("paraglider", 322)]
    public sealed partial class ParagliderFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>How much further back the camera stands while one flies (metres).</summary>
        const float CameraPull = 4.5f;
        /// <summary>The deeds: a flight this long (seconds), a glide this far (metres), climbing this much on a fire's heat.</summary>
        const float DeedFlight = 8f, DeedFar = 1000f, DeedClimb = 15f;

        static ParagliderFeature current;
        GameWorld world;
        CampfireFeature fires;
        Func<float, float, float> ground;
        /// <summary>By who flies them: an IAvatar, or the rig of somebody who is none (Fly).</summary>
        readonly Dictionary<object, Wing> wings = new();
        /// <summary>People of this game's own who fly (Falka), and their wings.</summary>
        readonly Dictionary<CharacterRig, Mesh> own = new();

        /// <summary>A glider someone flies: the sail on its frame, the harness, and how far out it is.</summary>
        sealed class Wing
        {
            public MeshInstance3D Canopy, Harness;
            public float Open;        // 0 folded .. 1 flying
            public float Bank;        // the roll it had last (folding away after a landing, it keeps it)
        }

        public void Init(GameWorld w)
        {
            world = w;
            current = this;
            fires = w.Feature<CampfireFeature>();
            ground = (x, z) => world.Terrain.HF.Height(x, z);
            Name = "Paragliders";
        }

        public override void _ExitTree() { if (current == this) current = null; }

        /// <summary>The warm air rising at a point (m/s), over the burning campfires.</summary>
        public static float LiftAt(float x, float y, float z)
        {
            var f = current?.fires;
            if (f == null || current.world?.Terrain?.HF == null) return 0f;
            return Glider.Lift(f.Fires, f.Now, x, y, z, current.ground);
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            var p = world.Player;
            if (p == null) return;
            // the camera stands back to get the wing in
            if (world.Cam != null) world.Cam.Pull = Mathf.MoveToward(world.Cam.Pull, p.Gliding ? CameraPull : 0f, dt * (p.Gliding ? 3f : 1.5f));
            Deeds(p);

            Tend(p, ((IAvatar)p).Present ? p.Rig : null, dt);
            foreach (var o in SharedWorld.Others) Tend(o, o.Present ? o.Rig : null, dt);
            foreach (var (rig, _) in own) Tend(rig, rig, dt);
            List<object> gone = null;
            foreach (var (who, wg) in wings)
                if (who != p && !(who is IAvatar a ? SharedWorld.Others.Contains(a) : own.ContainsKey((CharacterRig)who))) (gone ??= new()).Add(who);
            if (gone != null) foreach (var who in gone) Drop(who);
        }

        /// <summary>Somebody who is no player gets this wing whenever they are in the glide pose (null: no more).</summary>
        public void Fly(CharacterRig rig, Mesh wing) { if (wing == null) own.Remove(rig); else own[rig] = wing; }

        Mesh WingOf(object who) => who is CharacterRig r ? own[r] : who == (object)world.Player && world.Player.Racing ? GliderMeshes.Racing(0).Mesh : GliderMeshes.Wing(GliderMeshes.PaletteOf(((IAvatar)who).DisplayName));

        void Drop(object who)
        {
            var wg = wings[who];
            wg.Canopy.QueueFree(); wg.Harness.QueueFree();
            wings.Remove(who);
        }

        void Tend(object who, CharacterRig rig, float dt)
        {
            bool valid = rig != null && GodotObject.IsInstanceValid(rig);
            bool on = valid && rig.Pose == RigPose.Glide;
            wings.TryGetValue(who, out var wg);
            if (wg == null)
            {
                if (!on) return;
                wg = new Wing
                {
                    Canopy = new MeshInstance3D { Name = "Wing", Mesh = WingOf(who) },
                    Harness = new MeshInstance3D { Name = "Harness", Mesh = GliderMeshes.Harness },
                };
                AddChild(wg.Canopy); AddChild(wg.Harness);
                wings[who] = wg;
            }
            wg.Open = Mathf.MoveToward(wg.Open, on ? 1f : 0f, dt / (on ? Glider.OpenTime : Glider.StowTime));
            if (!valid || wg.Open <= 0f) { Drop(who); return; }
            if (on) wg.Bank = rig.GlideBank;

            // the glider: brought out, it swings up from behind the pilot and its wings spread out from the keel; put
            // away, it swings back and folds in
            float o = wg.Open, rise = Smooth(o);
            float spread = on ? BackOut(o) : rise;
            var chest = rig.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, GliderMeshes.ChestY, 0));
            var roll = new Basis(Vector3.Back, wg.Bank);
            var fold = new Basis(Vector3.Right, 1.1f * (1f - rise));
            var size = Basis.FromScale(new Vector3(0.12f + 0.88f * spread, 0.55f + 0.45f * rise, 0.7f + 0.3f * rise));
            wg.Canopy.GlobalTransform = chest * new Transform3D(roll * fold * size, Vector3.Zero);
            wg.Canopy.Visible = true;
            // the harness goes with the pilot's hips (they lean half as far into a turn: CharacterRig, RigPose.Glide)
            float hip = CharacterParts.HipY;
            wg.Harness.GlobalTransform = rig.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, hip, 0))
                * new Transform3D(new Basis(Vector3.Back, wg.Bank * 0.5f), Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(0, GliderMeshes.ChestY - hip, 0));
            wg.Harness.Visible = on || o > 0.5f;
        }

        static float Smooth(float t) { t = Mathf.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        /// <summary>Eases out past 1 and back (the canopy snapping open).</summary>
        static float BackOut(float t) { t = Mathf.Clamp(t, 0f, 1f) - 1f; return 1f + t * t * (2.2f * t + 1.2f); }

        // ---- the journal

        void Deeds(Player.PlayerCharacter p)
        {
            if (!p.Gliding) return;
            var journal = world.Feature<Journal.JournalFeature>();
            if (journal == null) return;
            if (p.GlideTime > DeedFlight) journal.Deed("glider");
            if (p.Flown > DeedFar) journal.Deed("long_glide");
            if (p.GlideLift > 0.5f && p.GlobalPosition.Y - p.GlideLowest > DeedClimb) journal.Deed("thermal");
        }

        // ---- MCP

        public string StateKey => "glide";
        public JsonNode McpState()
        {
            var p = world.Player;
            var g = p.GlobalPosition;
            var hf = world.Terrain.HF;
            var others = new JsonArray();
            foreach (var (who, wg) in wings)
                if (who != p) others.Add(new JsonObject { ["who"] = (who as IAvatar)?.DisplayName ?? Soaring.Model.SoarKinds.Keeper, ["open"] = Math.Round(wg.Open, 2) });
            return new JsonObject
            {
                ["gliding"] = p.Gliding, ["ready"] = p.GliderReady, ["why_not"] = p.Gliding ? null : p.GlideProblem(),
                ["open"] = Math.Round(p.GlideOpen, 2), ["airspeed"] = Math.Round(p.Airspeed, 2), ["climb"] = Math.Round(p.GlideClimb, 2),
                ["lift"] = Math.Round(p.GlideLift, 2), ["lift_here"] = Math.Round(LiftAt(g.X, g.Y, g.Z), 2),
                ["height_over_ground"] = Math.Round(g.Y - hf.Height(g.X, g.Z), 1), ["position"] = McpCtx.V3(g),
                ["heading_deg"] = Math.Round(Mathf.RadToDeg(p.Facing), 1), ["bank_deg"] = Math.Round(Mathf.RadToDeg(p.Rig.GlideBank), 1),
                ["flown_m"] = Math.Round(p.Flown, 1), ["flight_s"] = Math.Round(p.GlideTime, 1), ["flights"] = p.Flights,
                ["wing_colours"] = GliderMeshes.PaletteOf(p.Appearance.Name), ["others_flying"] = others,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("glide", "The paraglider. In the air with the ground at least " + Glider.MinClear + " m below (over a burning campfire's heat, " +
                "a double jump will do), on=true opens the wing (as Space does then; jump first, input_tap jump). Flying: input_hold move_* steers " +
                "toward that way (camera relative), sprint flies faster and sinks more, walk brakes, jump (or on=false) folds the wing. It " +
                "lands by itself on the ground or in the water, and folds against a wall. go teleports the player off a summit's edge " +
                "into the air, facing the valley, and opens the wing: 'summit' (the highest peak) or a peak's name (climb_state lists " +
                "them). Returns the glide state (as game_state.glide).",
                S.Object(("on", S.Bool("Open the wing (default true) or fold it.")),
                    ("go", S.Str("Teleport off a summit first: 'summit' or a peak's name."))), async (c, a) =>
                {
                    var p = world.Player;
                    if (a.Str("go") is string go)
                    {
                        var pk = go.Equals("summit", StringComparison.OrdinalIgnoreCase) || go.Length == 0 ? WorldLayout.Peaks.FirstOrDefault()
                            : WorldLayout.Peaks.FirstOrDefault(k => k.Name.Equals(go, StringComparison.OrdinalIgnoreCase));
                        if (pk == null) throw new McpToolException($"no peak called '{go}' (climb_state lists them)");
                        // off the summit's edge toward the middle of the valley, a little over the ground
                        var to = new Vector2(-pk.At.X, -pk.At.Z).Normalized();
                        float x = pk.At.X + to.X * (WorldLayout.SummitRadius + 2f), z = pk.At.Z + to.Y * (WorldLayout.SummitRadius + 2f);
                        float yaw = Mathf.Atan2(-to.X, -to.Y);
                        p.Teleport(new Vector3(x, world.Terrain.HF.Height(x, z) + Glider.MinClear + 3f, z), yaw);
                        world.Cam.Yaw = yaw; world.Cam.Snap();
                        await c.Frames(2);
                    }
                    if (a.Bool("on", true))
                    {
                        if (!p.Gliding && !p.OpenGlider()) throw new McpToolException("cannot open the wing here: " + p.GlideProblem());
                    }
                    else p.StowGlider();
                    await c.Frames(3);
                    return McpToolResult.Json(McpState());
                }, mutates: true);
        }
    }
}
