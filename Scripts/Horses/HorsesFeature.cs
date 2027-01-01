// Horses in the base game: a herd at Clover Ranch (a fenced paddock west of the village) and your own horse waiting by
// the plaza. Walk up and press E to ride; E again to get off; H whistles for the horse you rode last.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Horses
{
    [GameFeature("horses", 200)]
    public sealed partial class HorsesFeature : Node3D, IGameFeature, IMcpState, IActionSource, Hopping.IHopSource
    {
        public IEnumerable<Hopping.IHoppable> Hoppables => Horses;

        public readonly List<Horse> Horses = new();
        GameWorld world;
        public Horse LastRidden;
        double whistleCooldown;

        public void Init(GameWorld w)
        {
            world = w;
            AnimalMeshes.StartHorses();
            BuildPaddock();
            // another player whistles (their game asks ours, which moves the horses)
            SharedWorld.On("whistle", (who, id) => { var h = Horses.FirstOrDefault(x => x.Id == id); if (h != null) Call(h, who); });
            InitNames();
            InitPrize();
        }

        // ---- the paddock fence (a ring of posts and rails with a gate toward the stable)

        void BuildPaddock()
        {
            var c = WorldLayout.RanchCenter;
            float r = WorldLayout.RanchRadius;
            var b = new MeshBuilder();
            var body = new StaticBody3D { Name = "PaddockFence", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            AddChild(body);
            int n = 44;
            Vector3 P(int i)
            {
                float a = i * Mathf.Tau / n;
                float x = c.X + Mathf.Cos(a) * r, z = c.Z + Mathf.Sin(a) * r;
                return new Vector3(x, world.Terrain.HeightAt(x, z), z);
            }
            for (int i = 0; i < n; i++)
            {
                var p = P(i); var q = P(i + 1);
                var mid = (p + q) * 0.5f;
                // the gate: the segments facing the stable (north, -z)
                bool gate = (mid - new Vector3(c.X, 0, c.Z)).Normalized().Z < -0.97f;
                b.Cylinder(p + Vector3.Down * 0.3f, p + Vector3.Up * 1.2f, 0.1f, 0.09f, Palette.Wood, 8);
                b.Sphere(p + Vector3.Up * 1.22f, 0.1f, Palette.Wood, 4, 8);
                if (gate) continue;
                b.Beam(p + Vector3.Up * 0.5f, q + Vector3.Up * 0.5f, 0.08f, 0.12f, Palette.WoodLight);
                b.Beam(p + Vector3.Up * 0.95f, q + Vector3.Up * 0.95f, 0.08f, 0.12f, Palette.WoodLight);
                var d = q - p;
                var shape = new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(0.2f, 1.6f, d.Length()) },
                    Transform = new Transform3D(Basis.LookingAt(d.Normalized(), Vector3.Up), mid + Vector3.Up * 0.6f),
                };
                body.AddChild(shape);
            }
            AddChild(b.ToInstance("PaddockMesh"));
        }

        // ---- spawning

        /// <summary>The looks of horses about to be spawned: all built at once off the main thread, then waited for (a yield: not yet).</summary>
        static IEnumerable<bool> Bred(IEnumerable<HorseLook> looks)
        {
            foreach (var b in looks.Select(l => AnimalMeshes.HorseOf(l).Start()).ToList())
                while (!b.Wait(10)) yield return false;
        }

        Horse Spawn(string id, HorseLook look, Vector3 pos, float yaw, Vector3 home, float radius, bool owned)
        {
            var h = new Horse { Id = id, Name = "Horse_" + id, Home = home, HomeRadius = radius, Yaw = yaw, Owned = owned };
            h.SetLook(look);
            AddChild(h);
            h.GlobalPosition = pos + Vector3.Up * 0.2f;
            Horses.Add(h);
            world.Interactables.Add(h);
            return h;
        }

        void Clear()
        {
            foreach (var h in Horses) { world.Interactables.Remove(h); h.QueueFree(); }
            Horses.Clear();
            LastRidden = null;
        }

        public void NewGame() { foreach (var _ in Loading(null)) { } }
        public void Load(JsonNode data) { foreach (var _ in Loading(data)) { } }

        /// <summary>A horse at a time.</summary>
        public IEnumerable<float> Loading(JsonNode data) => data?["horses"] is JsonArray arr ? Saved(data, arr) : Fresh();

        IEnumerable<float> Fresh()
        {
            if (world.Player.Riding is Horse) Dismount();
            Clear();
            var rnd = new Random(42);
            var c = WorldLayout.RanchCenter;
            // your own horse, waiting at the plaza with a saddle
            var mine = new HorseLook { Name = "Clover", Coat = 1, Mane = 2, Pattern = "blaze", Saddle = 0, Tack = true };
            var ranch = new List<(HorseLook Look, float Yaw)>();
            for (int i = 0; i < 6; i++) ranch.Add((HorseLook.Random(rnd), (float)rnd.NextDouble() * Mathf.Tau));
            foreach (var _ in Bred(ranch.Select(r => r.Look).Append(mine))) yield return 0f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.1f, r = 8f + i * 3f;
                var p = world.Terrain.OnGround(c.X + Mathf.Cos(a) * r, c.Z + Mathf.Sin(a) * r);
                Spawn("ranch" + i, ranch[i].Look, p, ranch[i].Yaw, world.Terrain.OnGround(c.X, c.Z), WorldLayout.RanchRadius - 6f, false);
                yield return (i + 1) / 7f;
            }
            var spot = world.Terrain.OnGround(WorldLayout.Spawn.X + 6f, WorldLayout.Spawn.Z + 2f);
            var h = Spawn("clover", mine, spot, 0.6f, spot, 6f, true);
            LastRidden = h;
        }

        public JsonNode Save() => new JsonObject
        {
            ["horses"] = new JsonArray(Horses.Select(h => (JsonNode)h.ToJson()).ToArray()),
            ["last"] = LastRidden?.Id,
            ["riding"] = (world.Player.Riding as Horse)?.Id,
        };

        IEnumerable<float> Saved(JsonNode data, JsonArray arr)
        {
            if (world.Player.Riding is Horse) Dismount();
            Clear();
            var looks = arr.Select(n => HorseLook.FromJson(n["look"])).ToList();
            foreach (var _ in Bred(looks)) yield return 0f;
            foreach (var n in arr)
            {
                Put(n, looks[Horses.Count]);
                yield return Horses.Count / (float)arr.Count;
            }
            LastRidden = Horses.FirstOrDefault(h => h.Id == (string)data["last"]);
            var riding = Horses.FirstOrDefault(h => h.Id == (string)data["riding"]);
            if (riding != null) world.AfterLoad(() => MountDeferred(riding.Id));
        }

        void MountDeferred(string id) { var h = Horses.FirstOrDefault(x => x.Id == id); if (h != null) Mount(h); }

        static Vector3 V(JsonNode n) => n is JsonArray a && a.Count == 3 ? new Vector3((float)a[0], (float)a[1], (float)a[2]) : Vector3.Zero;

        // ---- riding

        const uint Walls = Terrain.LayerWorld | Terrain.LayerBuilding;

        /// <summary>Gets on a horse in reach, but not through a wall: one would be on its other side (a fence is no wall).</summary>
        public void Climb(Horse h)
        {
            if (!Carries(h)) { world.Toast(Loc.F("{0} is the prize of {1}, and carries nobody else", h.Look.Name, h.Winner)); return; }
            var up = Vector3.Up * 1.5f;
            if (Rays.Hit(GetWorld3D().DirectSpaceState, world.Player.GlobalPosition + up, h.GlobalPosition + up, Walls, out _)) world.Toast(Loc.T("There is a wall in between."));
            else Mount(h);
        }

        public void Mount(Horse h)
        {
            var p = world.Player;
            if (p.Riding != null || h.Rider != null || h.Puppet) return;
            p.Riding = h;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Rig.Pose = Characters.RigPose.Ride;
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
            h.SetRider(p);
            if (!h.Steed) { h.Owned = true; LastRidden = h; }
            world.SetMode(GameMode.Play);   // the camera follows the horse
            world.Cam.Target = h;
            world.Cam.TargetHeight = 2.0f;
            world.Cam.Distance = 8.5f;
            world.Cam.Yaw = h.Yaw;
            // (between the shafts of a carriage: one sits on its box)
            if (h.Harness is { } behind) { world.Feature<Carriages.CarriagesFeature>().OnBox(p, behind); return; }
            Events.Emit(Events.Mounted, h);
            if (!h.Steed) world.Toast(Loc.F("Riding {0}! W to go, Shift to gallop, E to get off.", h.Look.Name));
        }

        public void Dismount()
        {
            var p = world.Player;
            if (p.Riding is not Horse h) return;
            // (from the box of a carriage: beside that)
            var down = h.Harness is { } box && IsInstanceValid(box) ? box.Beside(0) : (Vector3?)null;
            p.Strumming = false;
            p.Rig.RowGripL = p.Rig.RowGripR = null;
            p.Rig.RowLean = 0f;
            h.SetRider(null);
            h.Settle();
            p.Riding = null;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.Rig.RideBounce = 0;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            p.Teleport(down ?? Beside(h), h.Yaw);
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = 6.5f;
            Events.Emit(Events.Dismounted, h);
        }

        static readonly CapsuleShape3D rider = new() { Radius = 0.28f, Height = 1.2f };

        /// <summary>Where one gets off: on its left, or where there is room and no wall in between; else one stands on its back.</summary>
        Vector3 Beside(Horse h)
        {
            var space = GetWorld3D().DirectSpaceState;
            var left = new Vector3(-Mathf.Cos(h.Yaw), 0, Mathf.Sin(h.Yaw));
            var ahead = new Vector3(-Mathf.Sin(h.Yaw), 0, -Mathf.Cos(h.Yaw));
            foreach (var to in new[] { left * 1.3f, left * -1.3f, ahead * -1.8f, ahead * 1.8f })
            {
                var spot = h.GlobalPosition + to;
                spot.Y = Math.Max(world.Terrain.HeightAt(spot), h.GlobalPosition.Y) + 0.1f;
                if (Rays.Hit(space, h.GlobalPosition + Vector3.Up * 1.2f, spot + Vector3.Up * 1.1f, HorseWay.Solid, out _)) continue;
                var q = new PhysicsShapeQueryParameters3D { Shape = rider, CollisionMask = HorseWay.Solid, Transform = new Transform3D(Basis.Identity, spot + Vector3.Up * 0.95f) };
                if (space.IntersectShape(q, 1).Count == 0) return spot;
            }
            return h.GlobalPosition + Vector3.Up * 1.6f;
        }

        public void Tick(double dt)
        {
            whistleCooldown -= dt;
            TickNames();
            if (world.Mode != GameMode.Play) return;
            var p = world.Player;
            if (p.Fainted) return;
            if (p.Riding != null)
            {
                if (p.Riding is Horse h && GameInput.JustPressed(GameInput.Interact) && world.Focus == null) { if (h.MayGetOff?.Invoke() ?? true) Dismount(); world.InteractUsed = true; }
                return;
            }
            if (GameInput.JustPressed(GameInput.Whistle) && whistleCooldown <= 0) Whistle();
            if (GameInput.JustPressed(GameInput.Emote)) Wave();
        }

        /// <summary>The HUD's keys (Core/PlayerActions.cs): riding a horse, or whistling for one.</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = world.Player;
            if (p.Fainted) yield break;
            if (p.Riding is Horse { Harness: var behind } on)
            {
                yield return PlayerAction.Keys(Loc.T("Faster / slower"), ActionSlot.Move, 0, GameInput.Forward, GameInput.Back);
                yield return PlayerAction.Keys(Loc.T("Steer"), ActionSlot.Move, 1, GameInput.Left, GameInput.Right);
                yield return PlayerAction.Key(GameInput.Sprint, behind != null ? Loc.T("Faster") : Loc.T("Gallop"), ActionSlot.Move, 2);
                if (behind == null) yield return PlayerAction.Key(GameInput.Jump, Loc.T("Jump"), ActionSlot.Move, 3);
                if (world.Focus == null) yield return PlayerAction.Key(GameInput.Interact, behind != null ? Loc.T("Get down") : on.MayGetOff != null ? Loc.T("Get off and end the ride") : Loc.T("Get off the horse"), ActionSlot.Context, 40);
                yield break;
            }
            if (p.Riding != null || p.OnCliff || p.OnLadder != null) yield break;
            bool any = LastRidden != null || AnyMine();
            yield return PlayerAction.Deed(GameInput.Whistle, Loc.T("Whistle for your horse"), "horse", 12, any ? null : Loc.T("You don't have a horse yet"));
            if (p.Seated == null && !p.Swimming) yield return PlayerAction.Deed(GameInput.Emote, Loc.T("Wave"), "wave", 20);
        }

        /// <summary>Whistles for a horse: the one asked for (the Pets page), else the last one ridden, else one's own.</summary>
        public void Whistle(Horse pick = null)
        {
            whistleCooldown = 1.5;
            var h = pick ?? LastRidden ?? Horses.FirstOrDefault(Mine);
            if (h == null) { world.Toast(Loc.T("You don't have a horse yet. Visit Clover Ranch!")); return; }
            var p = world.Player;
            if (!SharedWorld.Ask("whistle", h.Id)) Call(h, p);
            if (p.Seated == null) p.Rig.Pose = Characters.RigPose.Wave;
            GetTree().CreateTimer(1.0).Timeout += () => { if (p.Rig.Pose == Characters.RigPose.Wave) p.Rig.Pose = Characters.RigPose.Normal; };
            world.Toast(Loc.F("*whistle* {0} is coming!", h.Look.Name));
        }

        /// <summary>The horse comes after the player without being called (they were carried off: World/Storm.cs).</summary>
        public void Bring(Horse h)
        {
            if (h == null || h.Steed || world.Player.Riding != null) return;
            if (!SharedWorld.Ask("whistle", h.Id)) Call(h, world.Player);
        }

        /// <summary>The horse comes to this player (too far to hear: it arrives from just out of sight).</summary>
        void Call(Horse h, IAvatar who)
        {
            if (h.Rider != null || h.Puppet) return;
            var at = who.Ground;
            // (nor does it get out by itself of a wall it was put in, as it could be once: World/Hollow.cs)
            if (h.GlobalPosition.DistanceTo(at) > 160f || Hollow.Holds(world, h.GlobalPosition))
            {
                var back = -who.FacingDir; back.Y = 0;
                if (Arrival(at, back.LengthSquared() < 1e-4f ? Vector3.Back : back.Normalized()) is Vector3 spot) h.GlobalPosition = spot + Vector3.Up * 0.3f;
            }
            h.CallTo(at);
        }

        /// <summary>Where a horse from afar turns up: some way behind them, or else round about them, somewhere it has room to stand
        /// under the open sky (not in a house, a hedge, the river, nor inside a castle's wall). In the mountains wherever it is level
        /// enough, the nearer their own height the better. Null where there is no such place.</summary>
        Vector3? Arrival(Vector3 at, Vector3 back)
        {
            var space = GetWorld3D().DirectSpaceState;
            Vector3? best = null;
            float cost = float.MaxValue;
            foreach (float r in new[] { 40f, 32f, 24f, 16f, 9f })
            {
                bool wild = r < 40f || WorldLayout.Into(at.X, at.Z) > -42f;
                for (int i = 0; i < 16; i++)
                {
                    var p = at + back.Rotated(Vector3.Up, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * Mathf.Pi / 8f) * r;
                    var (floor, dear) = HorseWay.Measure(world, p.X, p.Z, world.Terrain.HeightAt(p.X, p.Z), wild);
                    if (dear is < 0f or >= HorseWay.Wet || HoldPlan.Current?.Within(p.X, p.Z) == true) continue;
                    p.Y = floor;
                    if (!Hollow.OpenSky(space, p + Vector3.Up)) continue;
                    if (!wild) return p;
                    float c = Mathf.Abs(floor - at.Y) + (40f - r) * 0.2f + i * 0.05f;
                    if (c < cost) { best = p; cost = c; }
                }
            }
            return best;
        }

        void Wave()
        {
            var p = world.Player;
            if (p.Seated != null) return;
            p.Rig.Pose = Characters.RigPose.Wave;
            GetTree().CreateTimer(1.6).Timeout += () => { if (p.Rig.Pose == Characters.RigPose.Wave) p.Rig.Pose = Characters.RigPose.Normal; };
        }

        // ---- MCP

        public string StateKey => "horses";
        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Horses.Count,
            ["riding"] = (world.Player.Riding as Horse)?.Look.Name,
            ["last_ridden"] = LastRidden?.Look.Name,
        };

        public void RegisterMcp(McpRegistry r)
        {
            RegisterNameTools(r);
            r.AddSync("horse_list", "Every horse: id, name, position, state, speed, distance to the player.", S.Object(), (c, a) =>
            {
                var arr = new JsonArray();
                foreach (var h in Horses)
                    arr.Add(new JsonObject
                    {
                        ["id"] = h.Id, ["name"] = h.Look.Name, ["position"] = McpCtx.V3(h.GlobalPosition), ["state"] = h.State.ToString(),
                        ["speed"] = Math.Round(h.Speed, 2), ["owned"] = h.Owned, ["prize_of"] = h.PrizeOf == null ? null : h.Winner, ["yours"] = Mine(h), ["distance"] = Math.Round(h.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1),
                        ["look"] = h.Look.ToJson(),
                    });
                return McpToolResult.Json(new JsonObject { ["horses"] = arr });
            });
            r.Add("horse_mount", "Gets on a horse (id; it is brought next to the player first) or off (dismount=true).", S.Object(
                ("id", S.Str("Horse id (horse_list).")), ("dismount", S.Bool("Get off."))), async (c, a) =>
                {
                    if (a.Bool("dismount", false)) Dismount();
                    else
                    {
                        var h = Horses.FirstOrDefault(x => x.Id == a.Str("id")) ?? LastRidden ?? throw new McpToolException("which horse? (horse_list)");
                        if (!Carries(h)) throw new McpToolException($"{h.Look.Name} is the prize of {h.Winner}, and carries nobody else");
                        if (world.Player.Riding != null) Dismount();
                        if (h.GlobalPosition.DistanceTo(world.Player.GlobalPosition) > 3f)
                        {
                            var p = world.Player.GlobalPosition + world.Player.FacingDir * 2f;
                            h.GlobalPosition = world.Terrain.OnGround(p.X, p.Z) + Vector3.Up * 0.2f;
                            h.Yaw = world.Player.Facing;
                        }
                        Mount(h);
                    }
                    await c.Frames(5);
                    return McpToolResult.Json(new JsonObject { ["riding"] = (world.Player.Riding as Horse)?.Id });
                }, mutates: true);
            r.Add("horse_whistle", "Whistles for the last ridden horse (it comes to the player).", S.Object(), async (c, a) =>
            {
                Whistle();
                await c.Frames(2);
                return McpToolResult.Json(new JsonObject { ["horse"] = LastRidden?.Id });
            }, mutates: true);
            r.AddSync("horse_look", "Changes a horse's look: name, coat (0..7), mane (0..5), pattern (solid/socks/blaze/pinto/dapple), saddle (fabric colour), tack.", S.Object(
                ("id", S.Str("Horse id.")), ("set", S.Any("Fields to change."))), (c, a) =>
                {
                    var h = Horses.FirstOrDefault(x => x.Id == a.Str("id")) ?? throw new McpToolException("unknown horse");
                    var j = h.Look.ToJson();
                    if (a.Obj("set") is JsonObject set) foreach (var kv in set) j[kv.Key] = kv.Value?.DeepClone();
                    h.SetLook(HorseLook.FromJson(j));
                    return McpToolResult.Json(h.Look.ToJson());
                }, mutates: true);
        }
    }
}
