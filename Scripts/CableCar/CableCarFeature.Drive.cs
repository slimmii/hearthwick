// Driving the cable car: E at the front of a cabin waiting at a station takes its controls (the player stands at its
// front window, facing the way it will go). From then on the cabins are not on the timetable but where the driver takes
// them (Driven): W drives the cabin the way the driver faces, S brakes and then backs it; both cabins hang on the same
// haul rope, so the other one always goes the other way (Manual). Near either station the rope slows them down by
// itself (EndBrake), so they come in gently and stop at the platform, where passengers get in and out. At the summit the
// driver turns round to face the way down, at the valley the way up. E at a station gets the driver out; the timetable
// then goes on from there, moved on so that both cabins have just come in (Shift, HandBack). A driver who is gone with
// the cabins out on the line (left the game) leaves them to run on to the station ahead by themselves.
//
// Multiplayer: the authority runs the cabins while someone drives them: a follower asks it for the controls
// ("cablecar_drive" cabin / -1) and sends its lever as it changes ("cablecar_throttle", in cabin 0's terms: + up); the
// cabins and the timetable's shift go out as an entity record (NetWrite / NetRead, Net/EntitySync.cs). The driver is
// sent as a rider of the cabin whose place is DriverUp or DriverDown (Net/RemotePlayer.cs stands them there).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.CableCar
{
    public sealed partial class CableCarFeature
    {
        /// <summary>A cabin's places for its driver (sent as the bench place): standing at the front facing up the line, or
        /// at the back facing down it.</summary>
        public const int DriverUp = 3, DriverDown = 4;
        /// <summary>A driven cabin's top speed, how quickly it gets there, how hard it brakes, how quickly it slows down on
        /// its own, and how hard the rope brakes it coming into a station.</summary>
        public const float DriveTop = 12f, DriveAccel = 0.9f, DriveBrake = 1.4f, DriveDrag = 0.12f, EndBrake = 0.9f;
        const int NoDriver = int.MinValue;

        /// <summary>Seconds the timetable runs ahead of the clock (a driver left the cabins at a station: it goes on from
        /// there).</summary>
        double shift;
        /// <summary>Someone drives the cabins (the timetable waits).</summary>
        public bool Driven { get; private set; }
        /// <summary>Who (their id in the multiplayer game; NoDriver: nobody, they run in by themselves).</summary>
        public int DriverId { get; private set; }
        /// <summary>Cabin 0 along the line while driven (cabin 1 is as far from the summit), its speed, its acceleration
        /// (the swing), the driver's lever (in cabin 0's terms: + up).</summary>
        float along0, speed0, accel0, correction;
        int throttle0;
        float reverseHold;
        /// <summary>The local player stands at a cabin's controls, facing up the line (or down it).</summary>
        bool driving, driverUp;
        int sentThrottle;
        double resendT;
        /// <summary>A tool holds the lever (null: the keys do), or drives to a station (-1: no).</summary>
        int? toolThrottle;
        int toolTo = -1;

        public bool Driving => driving && Riding;
        string NoSkipWhy => Driven ? Loc.N("Someone is driving the cable car: it comes when they bring it.") : SharedWorld.NoSkip;

        /// <summary>The timetable's clock: the shared one, moved on by what drivers did.</summary>
        double T => Clock + shift;

        /// <summary>Where cabin k is now: on the timetable, or where the driver has taken it.</summary>
        public CabinState CabinNow(int k) => Driven ? Manual(k) : Line.Cabin(k, T);

        /// <summary>Seconds until a cabin waits at this station (0: one does now; -1: nobody knows, someone drives).</summary>
        public float Due(int st) => Driven ? (DockedAt(st) != null ? 0f : -1f) : Line.Due(st, T, out _);

        CabinState Manual(int k)
        {
            float L = Line.Length;
            float a = k == 0 ? along0 : L - along0, v = k == 0 ? speed0 : -speed0;
            var c = new CabinState { Along = a, Speed = v, Accel = k == 0 ? accel0 : -accel0 };
            bool still = MathF.Abs(speed0) < 0.05f;
            c.Dock = still && a <= 0.05f ? 0 : still && a >= L - 0.05f ? 1 : -1;
            c.Up = c.Dock == 0 || (c.Dock < 0 && v >= 0f);
            c.Left = c.Dock >= 0 ? 0f : (v >= 0 ? L - a : a) / MathF.Max(1f, MathF.Abs(v));
            return c;
        }

        void InitDrive(GameWorld w)
        {
            DriverId = NoDriver;
            for (int st = 0; st < 2; st++) w.Interactables.Add(new ControlsPoint(this, st));
            SharedWorld.On("cablecar_drive", (who, arg) =>
            {
                if (!int.TryParse(arg, out int k)) return;
                if (k < 0)
                {
                    if (Driven && DriverId == who.NetId) Let();
                    return;
                }
                if (k > 1) return;
                if (Driven && DriverId != who.NetId && DriverHere()) { SharedWorld.Tell(who, "cablecar_cab", Loc.N("Someone else is at the cable car's controls.")); return; }
                var st = CabinNow(k);
                if (st.Dock < 0) { SharedWorld.Tell(who, "cablecar_cab", Loc.N("The cabin has left the station.")); return; }
                Seize(k, st.Dock, who.NetId);
            });
            SharedWorld.On("cablecar_throttle", (who, arg) =>
            {
                if (Driven && DriverId == who.NetId && int.TryParse(arg, out int th)) throttle0 = Math.Clamp(th, -1, 1);
            });
            SharedWorld.OnEvent("cablecar_cab", why =>
            {
                if (!Driving) return;
                driving = false;
                world.Toast(Loc.T(why));
            });
        }

        void ResetDrive()
        {
            shift = 0;
            Driven = false;
            DriverId = NoDriver;
            driving = false;
            along0 = speed0 = accel0 = correction = 0f;
            throttle0 = 0;
        }

        /// <summary>The authority hands the cabins to a driver (cabin k waits at station dock).</summary>
        void Seize(int k, int dock, int who)
        {
            if (!Driven)
            {
                float a = dock == 0 ? 0f : Line.Length;
                along0 = k == 0 ? a : Line.Length - a;
                speed0 = accel0 = 0f;
            }
            Driven = true;
            DriverId = who;
            throttle0 = 0;
        }

        /// <summary>The driver lets go: at a station the timetable takes over again; out on the line the cabins run on
        /// to the station ahead first.</summary>
        void Let()
        {
            if (Manual(0).Dock >= 0) HandBack();
            else { DriverId = NoDriver; throttle0 = 0; }
        }

        /// <summary>Back on the timetable, moved on so that it has the cabins just in at the stations they stand at.</summary>
        void HandBack()
        {
            int dock = Manual(0).Dock;
            double P = Line.Period, want = dock == 1 ? Line.Travel + CableLine.Dwell : 0.0;
            double p = ((Clock % P) + P) % P;
            shift = ((want - p) % P + P) % P;
            Driven = false;
            DriverId = NoDriver;
            speed0 = accel0 = 0f;
            throttle0 = 0;
        }

        bool DriverHere()
        {
            if (!Driven || DriverId == NoDriver) return false;
            if (driving || DriverId == SharedWorld.MyId) return Driving;
            return SharedWorld.ById(world.Player, DriverId) is IAvatar a && a.Present;
        }

        // ------------------------------------------------------------------ getting in and out

        /// <summary>Into a waiting cabin, at its controls.</summary>
        public void TakeControls(CableCabin c)
        {
            if (world.Player.Riding != null || c == null || c.State.Dock < 0) return;
            int dock = c.State.Dock;
            Mount(c, true, dock == 0);
            if (!SharedWorld.Ask("cablecar_drive", c.Index.ToString())) Seize(c.Index, dock, SharedWorld.MyId);
            world.Toast(dock == 0 ? Loc.F("You run the cable car! W takes it up to {0}, S brakes; it slows down by itself coming into a station.", Line.Peak.Name)
                : Loc.T("You run the cable car! W takes it down to the valley, S brakes; it slows down by itself coming into a station."));
            world.Feature<Journal.JournalFeature>()?.Deed("cable_operator");
        }

        /// <summary>Puts the player in a cabin, at its controls (facing up or down the line).</summary>
        void Mount(CableCabin c, bool controls, bool up)
        {
            var p = world.Player;
            if (p.Riding != null || c == null) return;
            p.Riding = c;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
            world.SetMode(GameMode.Play);
            world.Cam.Target = c;
            world.Cam.TargetHeight = 1.3f - CableLine.Hang;
            world.Cam.Distance = 11f;
            world.Cam.Yaw = c.Heading;
            world.Cam.Pitch = 0.2f;
            world.Cam.Snap();
            driving = controls;
            driverUp = up;
            sentThrottle = 0;
            toolThrottle = null;
            toolTo = -1;
            if (!Driven) Seize(c.Index, c.State.Dock >= 0 ? c.State.Dock : 0, SharedWorld.MyId);
            StandDriver();
        }

        /// <summary>The driver lets go of the controls (getting out: Alight).</summary>
        void LeaveControls()
        {
            if (!driving) return;
            driving = false;
            toolThrottle = null;
            toolTo = -1;
            if (!SharedWorld.Ask("cablecar_drive", "-1") && Driven) Let();
        }

        /// <summary>Where a cabin's driver stands (the feet), facing up or down the line.</summary>
        public Transform3D DriverStand(CableCabin c, bool up)
        {
            var local = new Vector3(c.Door * 0.4f, -CableLine.Hang, (up ? -1f : 1f) * (CableCarMeshes.CabL * 0.5f - 0.45f));
            return new Transform3D(new Basis(Vector3.Up, c.Rotation.Y + (up ? 0f : Mathf.Pi)), c.Swing.GlobalTransform * local);
        }

        void StandDriver()
        {
            var p = world.Player;
            if (p.Riding is not CableCabin c) return;
            var xf = DriverStand(c, driverUp);
            p.GlobalPosition = xf.Origin;
            float yaw = xf.Basis.GetEuler().Y;
            p.Facing = yaw;
            p.Rig.Rotation = new Vector3(0, yaw, 0);
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
        }

        // ------------------------------------------------------------------ every frame

        void DriveTick(double dt)
        {
            float fdt = (float)dt;
            if (driving && !Riding) driving = false;
            if (Driving)
            {
                var c = RidingCabin;
                var p = world.Player;
                bool keys = world.Mode == GameMode.Play && p.ControlsEnabled && !GameInput.Typing;
                // the lever as the driver sees it (+ the way they face), then in cabin 0's terms
                int axis = toolTo >= 0 ? (CabinNow(c.Index).Dock == toolTo ? 0 : (toolTo == 1) == driverUp ? 1 : -1)
                    : toolThrottle ?? (keys ? (Input.IsActionPressed(Names.Of(GameInput.Forward)) ? 1 : 0) - (Input.IsActionPressed(Names.Of(GameInput.Back)) ? 1 : 0) : 0);
                int th = axis * (driverUp ? 1 : -1) * (c.Index == 0 ? 1 : -1);
                if (SharedWorld.Follower)
                {
                    resendT -= dt;
                    if (th != sentThrottle || resendT <= 0) { SharedWorld.Ask("cablecar_throttle", th.ToString()); sentThrottle = th; resendT = 1.0; }
                }
                else
                {
                    if (!Driven) Seize(c.Index, Math.Max(0, c.State.Dock), SharedWorld.MyId);
                    DriverId = SharedWorld.MyId;
                    throttle0 = th;
                }
                if (keys && GameInput.JustPressed(GameInput.Skip)) world.Toast(Loc.T("You are at the controls: the cabin gets there as fast as you take it."));
                if (keys && GameInput.JustPressed(GameInput.Interact) && world.Focus == null && c.State.Dock < 0)
                    world.Toast(Loc.T("Bring the cabin into a station first; then E gets you out."));
            }
            if (!Driven) return;
            if (SharedWorld.Follower) Coast(fdt);
            else Step(fdt);
            // (at a station the driver turns round, to face the way back)
            if (Driving && CabinNow(RidingCabin.Index).Dock is int d && d >= 0) driverUp = d == 0;
        }

        /// <summary>The authority moves the cabins as the lever says (with nobody at it: on to the station ahead).</summary>
        void Step(float dt)
        {
            float L = Line.Length, v = speed0, old = v;
            int th = throttle0;
            bool here = DriverHere();
            if (!here) th = MathF.Abs(v) > 0.05f ? Math.Sign(v) : along0 < L * 0.5f ? -1 : 1;
            if (th != 0 && MathF.Abs(v) > 1e-4f && MathF.Sign(v) != th)
            {
                float nv = Mathf.MoveToward(v, 0f, DriveBrake * dt);
                if (nv == 0f) reverseHold = 0.6f;
                v = nv;
            }
            else if (th != 0)
            {
                if (reverseHold > 0f && MathF.Abs(v) < 1e-4f) reverseHold -= dt;
                else v = Mathf.MoveToward(v, th * DriveTop, DriveAccel * dt);
            }
            else
            {
                reverseHold = 0f;
                v = Mathf.MoveToward(v, 0f, DriveDrag * dt);
            }
            // the rope brakes them coming into a station, so they stop at its platform
            float toEnd = v > 0 ? L - along0 : v < 0 ? along0 : 0f;
            float lim = MathF.Sqrt(2f * EndBrake * MathF.Max(0f, toEnd)) + 0.15f;
            if (MathF.Abs(v) > lim) v = MathF.Sign(v) * lim;
            along0 += v * dt;
            if (along0 >= L) { along0 = L; v = 0f; }
            if (along0 <= 0f) { along0 = 0f; v = 0f; }
            accel0 = Mathf.Lerp(accel0, (v - old) / MathF.Max(dt, 1e-3f), 0.3f);
            speed0 = v;
            if (!here && Manual(0).Dock >= 0) HandBack();
        }

        /// <summary>A follower's copy runs on at the last speed it heard, the difference eased away.</summary>
        void Coast(float dt)
        {
            float c = correction * MathF.Min(1f, dt * 4f);
            correction -= c;
            along0 = Math.Clamp(along0 + speed0 * dt + c, 0f, Line.Length);
        }

        /// <summary>What the HUD says to the driver (Core/PlayerActions.cs).</summary>
        public IEnumerable<PlayerAction> DriveActions(GameWorld w)
        {
            var c = RidingCabin;
            if (c == null) yield break;
            var st = c.State;
            string where = st.Dock >= 0 ? StationShown(st.Dock) : st.Speed > 0.05f ? Loc.F("Up to {0}, {1:0} m to go", Line.Peak.Name, Line.Length - st.Along)
                : st.Speed < -0.05f ? Loc.F("Down to the valley, {0:0} m to go", st.Along) : Loc.T("Stopped on the line");
            yield return PlayerAction.Note(Loc.F("At the controls  {0:0} km/h  ·  {1}", MathF.Abs(st.Speed) * 3.6f, where));
            yield return PlayerAction.Key(GameInput.Forward, Loc.T(driverUp ? "Up" : "Down"), ActionSlot.Move, 0);
            yield return PlayerAction.Key(GameInput.Back, Loc.T("Brake / back"), ActionSlot.Move, 1);
        }

        // ------------------------------------------------------------------ between games

        /// <summary>The cable car's record (the authority's): the timetable's shift, and the cabins while driven.</summary>
        public void NetWrite(NetWriter w)
        {
            double P = Line.Period;
            w.Float((float)(((shift % P) + P) % P)).Byte((byte)(Driven ? 1 : 0)).Int(DriverId).Float(along0).Half(speed0).Half(accel0);
        }

        public void NetRead(NetReader r)
        {
            if (Line == null) return;
            shift = r.Float();
            bool driven = r.Byte() != 0;
            int driver = r.Int();
            float a = r.Float(), v = r.Half(), acc = r.Half();
            correction = a - along0;
            if (!Driven || MathF.Abs(correction) > 30f) { along0 = a; correction = 0f; }
            Driven = driven;
            DriverId = driver;
            speed0 = v;
            accel0 = acc;
        }

        // ------------------------------------------------------------------ the things to press E on

        /// <summary>The front of the cabin waiting at a station (the end it will go toward), beside the door.</summary>
        sealed class ControlsPoint : IInteractable
        {
            readonly CableCarFeature f; readonly int st;
            public ControlsPoint(CableCarFeature f, int st) { this.f = f; this.st = st; }
            public Vector3 InteractPoint => f.DockedAt(st) is CableCabin c
                ? c.Swing.GlobalTransform * new Vector3(c.Door * (CableCarMeshes.CabW * 0.5f + 0.3f), 1f - CableLine.Hang, (st == 0 ? -1f : 1f) * (CableCarMeshes.CabL * 0.5f - 0.15f))
                : new Vector3(0, -1000, 0);
            public float InteractRadius => 1.8f;
            public string InteractPrompt => Loc.T("Take the cable car's controls");
            public string InteractTitle => Loc.T("Cable car");
            public string InteractVerb => Loc.T("Take the controls");
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !f.Driven && f.DockedAt(st) != null;
            public void Interact(PlayerCharacter p) => f.TakeControls(f.DockedAt(st));
        }

        // ------------------------------------------------------------------ MCP

        void RegisterDriveMcp(McpRegistry r)
        {
            r.Add("cablecar_drive", "Runs the cable car from a cabin's controls, as E at the front of a waiting cabin and then W / S. on: true " +
                "takes the controls of the cabin waiting at the station the player stands in (teleport: true goes there first, from: valley or " +
                "summit, ringing for a cabin if none waits); false gets out (only at a station). throttle: 1 the way the driver faces, -1 " +
                "brake / back, held for seconds (default 3). to: valley or summit drives there and stops. stop: brakes to a standstill.",
                S.Object(("on", S.Bool("Take the controls (true) or get out (false).")), ("teleport", S.Bool("With on: true, go to the station first.")),
                    ("from", S.Str("With teleport: valley or summit (default the nearer).")),
                    ("throttle", S.Int("1 the way the driver faces, 0 coast, -1 brake / back.", -1, 1)), ("seconds", S.Num("How long to hold the throttle (default 3).", 0, 120)),
                    ("to", S.Str("valley or summit: drive there and stop.")), ("stop", S.Bool("Brake to a standstill."))), async (c, a) =>
            {
                if (Line == null) throw new McpToolException($"this world has no cable car ({CableLine.Report})");
                var on = a.OptBool("on");
                if (on == false)
                {
                    if (!Driving) throw new McpToolException("not at the controls");
                    if (RidingCabin.State.Dock < 0) throw new McpToolException("the cabin is out on the line: drive it into a station first (to: valley or summit)");
                    Alight();
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["driving"] = false, ["position"] = McpCtx.V3(world.Player.GlobalPosition) });
                }
                if (on == true && !Driving)
                {
                    if (Driven) throw new McpToolException("someone else is at the cable car's controls");
                    if (world.Player.Riding is Horses.Horse) world.Feature<Horses.HorsesFeature>()?.Dismount();
                    if (world.Player.Riding is Boats.Boat) world.Feature<Boats.BoatsFeature>()?.GetOut(false);
                    if (world.Player.Riding is Carriages.Carriage) world.Feature<Carriages.CarriagesFeature>()?.GetOut();
                    if (world.Player.Riding is Trains.TrainCar) throw new McpToolException("get off the train first");
                    if (Riding) Alight();
                    var pp = world.Player.GlobalPosition;
                    int st = a.Str("from") switch
                    {
                        "valley" or "bottom" => 0,
                        "summit" or "top" => 1,
                        null => (new P2(pp.X, pp.Z) - Line.Bottom).Length <= (new P2(pp.X, pp.Z) - Line.Top).Length ? 0 : 1,
                        var o => throw new McpToolException($"from must be valley or summit, not '{o}'"),
                    };
                    if (a.Bool("teleport", false))
                    {
                        world.Player.Teleport(StationXf(st) * new Vector3(0, 0.3f, -1.5f));
                        if (DockedAt(st) == null && SharedWorld.MaySkipTime && !SharedWorld.Ask("cablecar_call", st.ToString())) Call(st);
                        await c.WaitUntil(() => DockedAt(st) != null, 40, "a cabin");
                    }
                    var cp = new ControlsPoint(this, st);
                    var ip = cp.InteractPoint;
                    pp = world.Player.GlobalPosition;
                    if (DockedAt(st) == null) throw new McpToolException($"no cabin waits at {StationName(st)} (due in {Due(st):0} s)");
                    if (new Vector2(ip.X - pp.X, ip.Z - pp.Z).Length() > 6f) throw new McpToolException("walk onto the station's platform first (or teleport: true)");
                    TakeControls(DockedAt(st));
                    await c.Frames(3);
                }
                if (!Driving) throw new McpToolException("not at the controls (on: true takes them)");
                var cab = RidingCabin;
                try
                {
                    if (a.Str("to") is string to)
                    {
                        int want = to switch { "valley" or "bottom" => 0, "summit" or "top" => 1, _ => throw new McpToolException($"to must be valley or summit, not '{to}'") };
                        toolTo = want;
                        await c.WaitUntil(() => !Driving || CabinNow(cab.Index).Dock == want, 240, StationName(want));
                    }
                    else if (a.Bool("stop", false))
                    {
                        float v = CabinNow(cab.Index).Speed;
                        toolThrottle = MathF.Abs(v) < 0.05f ? 0 : (v > 0) == driverUp ? -1 : 1;
                        await c.WaitUntil(() => !Driving || MathF.Abs(CabinNow(cab.Index).Speed) < 0.05f, 60, "the cabin to stop");
                    }
                    else if (a.OptInt("throttle") is int th)
                    {
                        toolThrottle = Math.Clamp(th, -1, 1);
                        await c.Seconds(a.Num("seconds", 3));
                    }
                }
                finally { toolThrottle = null; toolTo = -1; }
                await c.Frames(2);
                var s = CabinNow(cab.Index);
                return McpToolResult.Json(new JsonObject
                {
                    ["driving"] = Driving, ["cabin"] = cab.Index, ["facing"] = driverUp ? "up" : "down", ["speed"] = Math.Round(s.Speed, 2),
                    ["along"] = Math.Round(s.Along, 1), ["length"] = Math.Round(Line.Length), ["at"] = s.Dock >= 0 ? StationName(s.Dock) : null,
                    ["position"] = McpCtx.V3(cab.GlobalPosition),
                });
            }, mutates: true, timeout: 300);
        }
    }
}
