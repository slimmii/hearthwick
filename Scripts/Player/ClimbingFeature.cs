// Climbing rock, the part around the player's own code (PlayerCharacter.Cliff.cs; the numbers are World/Cliffs.cs): the
// wheel that shows the climber's breath beside them (it comes up when some is spent, turns amber when little is left and
// red while out of breath), and the tools to look at it from outside (climb_state, cliff_find).
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Player
{
    [GameFeature("climbing", 320)]
    public sealed partial class ClimbingFeature : Node, IGameFeature
    {
        GameWorld world;
        StaminaWheel wheel;

        public void Init(GameWorld w) { world = w; }

        public void Tick(double dt)
        {
            if (wheel != null || UiRoot.Instance == null) return;
            wheel = new StaminaWheel { Name = "StaminaWheel", World = world };
            UiRoot.Instance.AddScreen(wheel);
        }

        public override void _ExitTree() { if (wheel != null && IsInstanceValid(wheel)) wheel.QueueFree(); }

        /// <summary>The nearest place to start a climb from: ground to stand on with rock in front of it. Where to stand,
        /// the way to face (a unit vector, level) and how high the rock goes before the next place to stand.</summary>
        public static bool FindCliff(Heightfield hf, float x, float z, float radius, out Vector3 stand, out Vector3 toward, out float height)
        {
            stand = default; toward = default; height = 0f;
            for (float r = 0f; r <= radius; r += 1f)
            {
                int n = Math.Max(1, (int)(Mathf.Tau * r / 1f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n, qx = x + Mathf.Cos(a) * r, qz = z + Mathf.Sin(a) * r;
                    if (!WorldLayout.Inside(qx, qz, WorldLayout.EdgeMargin + 4f) || Cliffs.Angle(hf, qx, qz) > 30f || !float.IsNaN(hf.WaterAt(qx, qz))) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        float b = Mathf.Tau * k / 8f, dx = Mathf.Cos(b), dz = Mathf.Sin(b);
                        if (!Cliffs.Face(hf, qx + dx * 0.9f, qz + dz * 0.9f, out var up, 3f) || up.X * dx + up.Z * dz < 0.85f) continue;
                        // how high: on up the rock until it eases
                        float h0 = hf.Height(qx, qz), t = 0.9f;
                        while (t < 80f && Cliffs.Angle(hf, qx + up.X * t, qz + up.Z * t) > Cliffs.StandAngle) t += 0.25f;
                        stand = new Vector3(qx, h0, qz);
                        toward = new Vector3(up.X, 0, up.Z);
                        height = hf.Height(qx + up.X * t, qz + up.Z * t) - h0;
                        return true;
                    }
                }
            }
            return false;
        }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("climb_state", "Climbing rock: whether the player holds on to a cliff (on_cliff), their breath (stamina of " +
                "max_stamina; winded: out of breath, no hold until some is back), how far they lean in, how steep the ground under them " +
                "is (degrees; over 48 nobody walks it, over 50 it is climbed), whether they are wedged (held up between things too steep to stand on: " +
                "push on for 3 seconds and they scramble out), metres climbed, and the mountains' peaks. To climb: stand " +
                "before rock (cliff_find), turn the camera to face it and input_hold move_forward; on the rock move_forward / move_back " +
                "go up / down, move_left / move_right along it, jump leaps, walk (Ctrl) lets go.", S.Object(), (c, a) =>
            {
                var p = c.W.Player;
                var hf = c.W.Terrain.HF;
                var g = p.GlobalPosition;
                var peaks = new JsonArray();
                foreach (var pk in WorldLayout.Peaks)
                    peaks.Add(new JsonObject
                    {
                        ["name"] = pk.Name, ["x"] = Math.Round(pk.At.X, 1), ["z"] = Math.Round(pk.At.Z, 1), ["height"] = Math.Round(pk.Height, 1),
                        ["distance"] = Math.Round(new Vector2(g.X - pk.At.X, g.Z - pk.At.Z).Length()),
                    });
                return McpToolResult.Json(new JsonObject
                {
                    ["on_cliff"] = p.OnCliff, ["stamina"] = Math.Round(p.Stamina, 1), ["max_stamina"] = Cliffs.Stamina, ["winded"] = p.Winded,
                    ["lean_deg"] = Math.Round(Mathf.RadToDeg(p.CliffLean), 1), ["climbed_m"] = Math.Round(p.Climbed, 1),
                    ["cliff_at"] = p.OnCliff ? McpCtx.V3(p.CliffAt) : null,
                    ["position"] = McpCtx.V3(g), ["ground"] = Math.Round(hf.Height(g.X, g.Z), 2),
                    ["steepness_deg"] = Math.Round(Cliffs.Angle(hf, g.X, g.Z), 1), ["on_floor"] = p.IsOnFloor(), ["wedged"] = p.Wedged,
                    ["in_mountains"] = WorldLayout.InMountains(new P2(g.X, g.Z)), ["mountains"] = WorldLayout.MountainsName, ["peaks"] = peaks,
                });
            });

            reg.Add("wedge_check", "Looks for gaps and gullies that hold whoever falls into them (World/WedgeCheck.cs): bodies as large as a player " +
                "slide down over a piece of the world, and those that end up hanging without a floor are wedged. For each it says whether the player " +
                "would find a way out and where to (Player/PlayerCharacter.Wedge.cs). Run it round a castle or a mountain after changing its shape.", S.Object(
                    ("x", S.Num("World x (default: the player's).")), ("z", S.Num("World z.")),
                    ("radius", S.Num("How far round it, metres (default 60).")), ("count", S.Int("How many bodies (default 400).")),
                    ("up", S.Num("How high over the ground they are let go at most (default 4; more round tall walls).")),
                    ("seed", S.Int("Other places with another number (default 1)."))), async (c, a) =>
                {
                    var p = c.W.Player.GlobalPosition;
                    var res = await WedgeCheck.Run(c.W, new Vector3((float)a.Num("x", p.X), 0f, (float)a.Num("z", p.Z)), (float)a.Num("radius", 60),
                        Math.Clamp((int)a.Num("count", 400), 1, 3000), (float)a.Num("up", 4), (int)a.Num("seed", 1));
                    var spots = new JsonArray();
                    int held = 0;
                    foreach (var s in res.Wedged)
                    {
                        if (s.Out == null) held++;
                        if (spots.Count < 60) spots.Add(new JsonObject { ["at"] = McpCtx.V3(s.At), ["way_out"] = s.Out is Vector3 o ? McpCtx.V3(o) : null });
                    }
                    return McpToolResult.Json(new JsonObject { ["dropped"] = res.Dropped, ["wedged"] = res.Wedged.Count, ["no_way_out"] = held, ["spots"] = spots });
                });

            reg.Add("cliff_find", "The nearest place to start a climb near a point (default: the player): where to stand, the yaw to face " +
                "the rock (camera_set yaw_deg, then input_hold move_forward climbs) and how high the rock is to the next ledge. go: true " +
                "stands the player there facing it, the camera behind, with all their breath.", S.Object(
                    ("x", S.Num("World x (default: the player's).")), ("z", S.Num("World z.")),
                    ("radius", S.Num("How far to look, metres (default 80).")),
                    ("go", S.Bool("Teleport the player there, facing the rock."))), async (c, a) =>
                {
                    var w = c.W;
                    var hf = w.Terrain.HF;
                    var p = w.Player.GlobalPosition;
                    float x = (float)a.Num("x", p.X), z = (float)a.Num("z", p.Z);
                    if (!FindCliff(hf, x, z, (float)a.Num("radius", 80), out var stand, out var toward, out float height))
                        return McpToolResult.Json(new JsonObject { ["found"] = false });
                    float yaw = Mathf.Atan2(-toward.X, -toward.Z);
                    if (a.OptBool("go") == true)
                    {
                        w.Player.Teleport(stand + Vector3.Up * 0.1f, yaw);
                        w.Player.Rest();
                        w.Cam.Yaw = yaw;
                        w.Cam.Snap();
                        await c.Frames(3);
                    }
                    return McpToolResult.Json(new JsonObject
                    {
                        ["found"] = true, ["stand"] = McpCtx.V3(stand), ["yaw_deg"] = Math.Round(Mathf.RadToDeg(yaw), 1),
                        ["cliff_height"] = Math.Round(height, 1), ["position"] = McpCtx.V3(w.Player.GlobalPosition),
                    });
                }, mutates: true);
        }
    }

    /// <summary>The climber's breath, drawn as a ring beside them.</summary>
    public sealed partial class StaminaWheel : Control
    {
        public GameWorld World;
        float shown, level = 1f;

        static readonly Color Back = new(0.17f, 0.11f, 0.07f, 0.6f), Rim = new(1f, 0.97f, 0.9f, 0.9f);
        static readonly Color Full = new(0.56f, 0.84f, 0.36f), Low = new(0.96f, 0.67f, 0.22f), Out = new(0.92f, 0.33f, 0.24f);

        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; }

        public override void _Process(double delta)
        {
            var p = World?.Player;
            bool want = p != null && World.Mode == GameMode.Play && (p.OnCliff || p.Stamina < Cliffs.Stamina - 0.5f);
            shown = Mathf.MoveToward(shown, want ? 1f : 0f, (float)delta * (want ? 8f : 2.5f));
            if (p != null) level = Mathf.Lerp(level, p.Stamina / Cliffs.Stamina, 1f - Mathf.Exp(-(float)delta * 18f));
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
            // beside the climber, nearer when they are far from the camera
            float dist = cam.GlobalPosition.DistanceTo(head);
            var c = cam.UnprojectPosition(head) + new Vector2(Mathf.Clamp(420f / Mathf.Max(dist, 1f), 34f, 96f), -4f);
            float r = 17f, a = shown;
            // out of breath: the ring throbs red
            float throb = p.Winded ? 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 9f) : 1f;
            var col = p.Winded ? Out : level < Cliffs.Tired / Cliffs.Stamina ? Low : Full;
            DrawArc(c, r, 0f, Mathf.Tau, 40, new Color(Back, Back.A * a), 10f, true);
            if (level > 0.004f)
                DrawArc(c, r, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * level, Math.Max(4, (int)(40 * level)), new Color(col, a * throb), 6.5f, true);
            else if (p.Winded) DrawArc(c, r, 0f, Mathf.Tau, 40, new Color(Out, a * throb * 0.5f), 6.5f, true);
            DrawArc(c, r + 5.6f, 0f, Mathf.Tau, 40, new Color(Rim, Rim.A * a * 0.55f), 1.2f, true);
        }
    }
}
