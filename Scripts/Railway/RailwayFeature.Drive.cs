// Driving the train: E at the locomotive's cab while the train stands still puts the player in it, standing on the cab's
// floor (TrainMeshes.CabStand), and from then on the train goes as they drive it (Train.Drive) instead of from stop to
// stop: W gives it steam, S brakes and, once it stands, backs it up; let go and it rolls on, slowly losing speed.
// Standing still at a platform it is at that station (Train.PlatformAt), so passengers get on and off; E there, or
// wherever it stands still off a bridge, leaves the cab, and the train goes on by itself (Train.Release). Nobody skips
// time or calls the train while someone drives it.
//
// Multiplayer: the authority runs the train, so a follower who takes the cab asks it ("train_drive" 1 / 0) and sends its
// lever whenever it changes ("train_throttle"); the train's record says who drives (Net/EntitySync.cs), and the driver
// is sent as a rider of car 0, the locomotive, which the others' games stand in the cab (Net/RemotePlayer.cs). A
// driver who leaves the game hands the train back.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Trains
{
    public sealed partial class RailwayFeature
    {
        /// <summary>Slower than this the train counts as standing still (one may get into or out of the cab).</summary>
        const float StillSpeed = 0.3f;
        int sentThrottle;
        double resendT;
        /// <summary>A tool holds the lever (null: the keys do), or drives to a station (autoTo).</summary>
        int? toolThrottle;
        StationSite autoTo;

        /// <summary>The player stands in the cab and drives.</summary>
        public bool Driving => world.Player.Riding is TrainCar { Index: 0 };

        string NoSkipWhy => Train?.Driven == true ? Loc.N("Someone is driving the train: it stops where they stop it.") : SharedWorld.NoSkip;

        void InitDrive(GameWorld w)
        {
            w.Interactables.Add(new CabPoint(this));
            w.Interactables.Add(new LeaveCabPoint(this));
            SharedWorld.On("train_drive", (who, arg) =>
            {
                if (arg == "1")
                {
                    if (Train.Driven && Train.DriverId != who.NetId && DriverHere()) { SharedWorld.Tell(who, "train_cab", Loc.N("Someone else is driving the train.")); return; }
                    if (!Train.Driven && MathF.Abs(Train.Speed) > StillSpeed * 3f) { SharedWorld.Tell(who, "train_cab", Loc.N("The train is moving: wait until it stands.")); return; }
                    Train.Driven = true;
                    Train.DriverId = who.NetId;
                    Train.Throttle = 0;
                }
                else if (Train.Driven && Train.DriverId == who.NetId) Train.Release();
            });
            SharedWorld.On("train_throttle", (who, arg) =>
            {
                if (Train.Driven && Train.DriverId == who.NetId && int.TryParse(arg, out int th)) Train.Throttle = Math.Clamp(th, -1, 1);
            });
            // (refused by the authority: out of the cab again)
            SharedWorld.OnEvent("train_cab", why =>
            {
                if (!Driving) return;
                LeaveCab(true);
                world.Toast(Loc.T(why));
            });
        }

        /// <summary>Is whoever drives the train still in the cab? (The authority asks: a driver who left hands it back.)</summary>
        bool DriverHere()
        {
            if (!Train.Driven) return false;
            if (Driving || Train.DriverId == SharedWorld.MyId) return Driving;
            return SharedWorld.ById(world.Player, Train.DriverId) is IAvatar a && a.Present;
        }

        /// <summary>Into the cab: the player stands at the controls and the train is theirs to drive.</summary>
        public void EnterCab()
        {
            var p = world.Player;
            if (p.Riding != null || Train == null) return;
            var loco = Train.Cars[0];
            p.Riding = loco;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
            world.SetMode(GameMode.Play);
            world.Cam.Target = loco;
            world.Cam.TargetHeight = 2.4f;
            world.Cam.Distance = 11f;
            world.Cam.Yaw = loco.Heading;
            world.Cam.Pitch = 0.25f;
            world.Cam.Snap();
            sentThrottle = 0;
            toolThrottle = null;
            autoTo = null;
            if (!SharedWorld.Ask("train_drive", "1"))
            {
                Train.Driven = true;
                Train.DriverId = SharedWorld.MyId;
                Train.Throttle = 0;
            }
            StandDriver();
            world.Toast(Loc.T("You are the driver! W gives it steam, S brakes (and backs up once it stands). Stand still at a platform to let passengers on and off."));
            world.Feature<Journal.JournalFeature>()?.Deed("engine_driver");
        }

        /// <summary>Out of the cab, beside the locomotive (on the platform at a station). Only while the train stands
        /// still and off a bridge, unless forced (a new game, a load, refused by the authority).</summary>
        public bool LeaveCab(bool force = false)
        {
            var p = world.Player;
            if (p.Riding is not TrainCar { Index: 0 } loco) return false;
            float s = Train.S - loco.Offset;
            if (!force)
            {
                if (MathF.Abs(Train.Speed) > StillSpeed) { world.Toast(Loc.T("Bring the train to a stop first (S brakes).")); return false; }
                if (hf.OnRailBridge(s)) { world.Toast(Loc.T("Not up here on the bridge: drive on a little first.")); return false; }
            }
            var st = Train.State == TrainState.Dwelling ? Train.AtStation : null;
            p.Riding = null;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            if (!SharedWorld.Ask("train_drive", "0")) Train.Release();
            toolThrottle = null;
            autoTo = null;
            // down onto the platform beside the cab (out in the country, on the right of the track)
            int side = st?.Side ?? 1;
            var r = Side(s) * side;
            var spot = loco.CabStand.Origin + r * (StationSite.EdgeOffset + 1.2f);
            spot.Y = MathF.Max(world.Terrain.HeightAt(spot), loco.GlobalPosition.Y + (st != null ? Heightfield.PlatformRise : -0.4f)) + 0.15f;
            float face = Mathf.Atan2(r.X, r.Z);
            p.Teleport(spot, face);
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = 6.5f;
            world.Cam.Yaw = face;
            world.Cam.Snap();
            if (!force) world.Toast(st != null ? Loc.F("You leave the train at {0}; it goes on by itself.", st.Name) : Loc.T("You climb down from the cab; the train goes on by itself."));
            return true;
        }

        /// <summary>Every frame, before the train moves: the lever from the keys (or a tool) to the train, or to the
        /// authority that runs it; a driver who has gone hands the train back.</summary>
        void DriveTick(double dt)
        {
            if (!Driving)
            {
                if (!SharedWorld.Follower && Train.Driven && !DriverHere()) Train.Release();
                return;
            }
            var p = world.Player;
            bool keys = world.Mode == GameMode.Play && p.ControlsEnabled && !GameInput.Typing;
            int th = autoTo != null ? AutoThrottle() : toolThrottle
                ?? (keys ? (Input.IsActionPressed(Names.Of(GameInput.Forward)) ? 1 : 0) - (Input.IsActionPressed(Names.Of(GameInput.Back)) ? 1 : 0) : 0);
            if (SharedWorld.Follower)
            {
                // (sent when it changes, and again now and then in case the authority missed it)
                resendT -= dt;
                if (th != sentThrottle || resendT <= 0) { SharedWorld.Ask("train_throttle", th.ToString()); sentThrottle = th; resendT = 1.0; }
            }
            else
            {
                Train.Driven = true;
                Train.DriverId = SharedWorld.MyId;
                Train.Throttle = th;
            }
            if (keys && GameInput.JustPressed(GameInput.Skip)) world.Toast(Loc.T("You are driving: the train gets there as fast as you take it."));
            if (keys && GameInput.JustPressed(GameInput.Interact) && world.Focus == null && MathF.Abs(Train.Speed) > StillSpeed)
                world.Toast(Loc.T("Bring the train to a stop first (S brakes), then E leaves the cab."));
        }

        /// <summary>The driver on the cab's floor, facing forward.</summary>
        void StandDriver()
        {
            var p = world.Player;
            if (p.Riding is not TrainCar { Index: 0 } loco) return;
            p.GlobalPosition = loco.CabStand.Origin;
            p.Facing = loco.Rotation.Y;
            p.Rig.Rotation = new Vector3(0, loco.Rotation.Y, 0);
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
        }

        /// <summary>The lever that takes the train to autoTo's platform and stands it there: full steam while far,
        /// braking so it stops at the platform's middle.</summary>
        int AutoThrottle()
        {
            float d = Train.Ahead(autoTo), v = Train.Speed;
            float want = MathF.Abs(d) < 1.5f ? 0f : MathF.Min(Train.Cruise, MathF.Sqrt(2f * Train.DriveBrake * 0.6f * MathF.Max(0f, d)));
            if (want == 0f && MathF.Abs(v) < 0.05f) return 0;
            if (v > want + 0.4f) return -1;
            if (v < want - 0.4f) return 1;
            return 0;
        }

        // ------------------------------------------------------------------ the things to press E on

        /// <summary>The cab's open side, on the side of the track the player is on.</summary>
        sealed class CabPoint : IInteractable
        {
            readonly RailwayFeature f;
            public CabPoint(RailwayFeature f) { this.f = f; }
            public Vector3 InteractPoint
            {
                get
                {
                    var loco = f.Train.Cars[0];
                    var local = loco.GlobalTransform.AffineInverse() * f.world.Player.GlobalPosition;
                    float sx = local.X < 0 ? -1f : 1f;
                    return loco.GlobalTransform * new Vector3(sx * 1.5f, 1.2f, TrainMeshes.CabStand.Z);
                }
            }
            public float InteractRadius => 2.4f;
            public string InteractPrompt => Loc.T("Drive the train");
            public string InteractTitle => Loc.T("Locomotive");
            public string InteractVerb => Loc.T("Drive");
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !f.Train.Driven && MathF.Abs(f.Train.Speed) < StillSpeed;
            public void Interact(PlayerCharacter p) => f.EnterCab();
        }

        sealed class LeaveCabPoint : IInteractable
        {
            readonly RailwayFeature f;
            public LeaveCabPoint(RailwayFeature f) { this.f = f; }
            public Vector3 InteractPoint => f.world.Player.Riding?.GlobalPosition ?? new Vector3(0, -1000, 0);
            public float InteractRadius => 50f;
            public bool WhileRiding => true;
            public string InteractPrompt => f.Train.State == TrainState.Dwelling && f.Train.AtStation != null ? Loc.F("Leave the cab at {0}", f.Train.AtStation.Name) : Loc.T("Climb down from the cab");
            public bool CanInteract(PlayerCharacter p) => p.Riding is TrainCar { Index: 0 } loco && MathF.Abs(f.Train.Speed) < StillSpeed && !f.hf.OnRailBridge(f.Train.S - loco.Offset);
            public void Interact(PlayerCharacter p) => f.LeaveCab();
        }

        // ------------------------------------------------------------------ MCP

        void RegisterDriveMcp(McpRegistry r)
        {
            r.Add("train_drive", "Drives the train from the locomotive's cab, as E at the cab and then W / S. on: true gets into the cab (the " +
                "train must stand still and nobody else drive it; teleport: true stands the player at the cab first), false climbs down " +
                "(it must stand still). throttle: 1 steam, 0 coast, -1 brake (backs up once it stands), held for seconds (default 3), " +
                "then the keys have the lever again. station: drives on to that station (id or name) and stops at its platform. " +
                "stop: brakes to a standstill. Returns the speed, where the train is and the next station.",
                S.Object(("on", S.Bool("Into the cab (true) or out of it (false).")), ("teleport", S.Bool("With on: true, go to the cab first.")),
                    ("throttle", S.Int("1 steam, 0 coast, -1 brake / back up.", -1, 1)), ("seconds", S.Num("How long to hold the throttle (default 3).", 0, 120)),
                    ("station", S.Str("Drive to this station's platform and stop.")), ("stop", S.Bool("Brake to a standstill."))), async (c, a) =>
            {
                if (Train == null) throw new McpToolException("this world has no railway");
                var on = a.OptBool("on");
                if (on == false)
                {
                    if (!Driving) throw new McpToolException("not in the cab");
                    if (!LeaveCab()) throw new McpToolException(MathF.Abs(Train.Speed) > StillSpeed ? "the train is moving: stop first (stop: true)" : "not on a bridge: drive on a little first");
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["driving"] = false, ["position"] = McpCtx.V3(world.Player.GlobalPosition) });
                }
                if (on == true && !Driving)
                {
                    if (Train.Driven) throw new McpToolException("someone else is driving the train");
                    if (MathF.Abs(Train.Speed) > StillSpeed) throw new McpToolException($"the train is moving ({Train.Speed:0.0} m/s): wait until it stands");
                    if (world.Player.Riding is Horses.Horse) world.Feature<Horses.HorsesFeature>()?.Dismount();
                    if (world.Player.Riding is Boats.Boat) world.Feature<Boats.BoatsFeature>()?.GetOut(false);
                    if (world.Player.Riding is Carriages.Carriage) world.Feature<Carriages.CarriagesFeature>()?.GetOut();
                    if (Riding) Alight();
                    if (world.Player.Riding != null) throw new McpToolException("get off what you ride first");
                    var cab = new CabPoint(this);
                    if (a.Bool("teleport", false)) world.Player.Teleport(cab.InteractPoint with { Y = MathF.Max(world.Terrain.HeightAt(cab.InteractPoint), Train.Cars[0].GlobalPosition.Y) + 0.2f });
                    var ip = cab.InteractPoint;
                    var pp = world.Player.GlobalPosition;
                    if (new Vector2(ip.X - pp.X, ip.Z - pp.Z).Length() > cab.InteractRadius + 0.5f)
                        throw new McpToolException($"the cab is {new Vector2(ip.X - pp.X, ip.Z - pp.Z).Length():0} m away: walk up to the locomotive (or teleport: true)");
                    EnterCab();
                    await c.Frames(3);
                }
                if (!Driving) throw new McpToolException("not in the cab (on: true gets in)");
                try
                {
                    if (a.Str("station") is string want)
                    {
                        var st = rail.Stations.FirstOrDefault(x => string.Equals(x.Id, want, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, want, StringComparison.OrdinalIgnoreCase))
                                 ?? throw new McpToolException($"no station '{want}' (railway_info)");
                        autoTo = st;
                        await c.WaitUntil(() => !Driving || (Train.State == TrainState.Dwelling && Train.AtStation == st && MathF.Abs(Train.Speed) < 0.05f), 280, $"the train to stop at {st.Name}");
                    }
                    else if (a.Bool("stop", false))
                    {
                        toolThrottle = Train.Speed > 0 ? -1 : 1;
                        await c.WaitUntil(() => !Driving || MathF.Abs(Train.Speed) < 0.05f, 60, "the train to stop");
                    }
                    else if (a.OptInt("throttle") is int th)
                    {
                        toolThrottle = Math.Clamp(th, -1, 1);
                        await c.Seconds(a.Num("seconds", 3));
                    }
                }
                finally { toolThrottle = null; autoTo = null; }
                await c.Frames(2);
                var next = Train.DriveNext();
                return McpToolResult.Json(new JsonObject
                {
                    ["driving"] = Driving, ["speed"] = Math.Round(Train.Speed, 2), ["kmh"] = Math.Round(Train.Speed * 3.6f),
                    ["at"] = Train.State == TrainState.Dwelling ? Train.AtStation?.Name : null,
                    ["next"] = next?.Name, ["metres_to_next"] = next != null ? Math.Round(Train.Ahead(next)) : null,
                    ["position"] = McpCtx.V3(Train.Cars[0].GlobalPosition),
                });
            }, mutates: true, timeout: 300);
        }
    }
}
