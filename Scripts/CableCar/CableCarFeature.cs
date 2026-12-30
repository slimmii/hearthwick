// The cable car (its line: Model/CableLine.cs; its meshes: CableCarMeshes.cs): two cabins on two ropes between a
// station at the foot of the mountains and one beside the highest summit, over the towers the line needs. One goes up
// while the other comes down; each waits at its station for a while (CableLine.Dwell), then sets off again.
//
// Riding: walk up to the cabin waiting at a station and press E to get in (you sit on its bench, the camera follows
// it); E gets you out once it waits at the other end, T skips the rest of the trip. With no cabin there, E on the bell
// rings for one (the clock moves on by about as long as you would have waited, as the train's timetable does).
//
// Driving: E at the front of a waiting cabin takes its controls instead (CableCarFeature.Drive.cs): the cabins go as
// the player drives them until they get out at a station, and then the timetable goes on from there.
//
// Multiplayer: where the cabins are is a function of the shared clock (moved on by Shift after someone drove them), so
// every game sees them in the same place; only Shift and, while someone drives, the cabins go out (an entity record).
// A bell rung or a trip skipped by a follower goes to the authority (SharedWorld.Ask), whose clock jump comes back to
// everyone. A rider is sent as on the train (StateFlags.OnTrain, NetCar + the cabin, the bench place).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.CableCar
{
    /// <summary>A cabin of the cable car: its origin is the carriage on the rope, facing up the line; the cabin hangs
    /// under it (Swing) and swings a little as it speeds up and slows down.</summary>
    public sealed partial class CableCabin : Node3D, IHeading, IActionSource
    {
        public CableCarFeature Feature;
        public int Index;
        public CabinState State;
        public Node3D Swing, Carriage;
        float swing, swingV;
        /// <summary>Which side the door is on (cabin local x): toward the line's middle, where the platforms are.</summary>
        public int Door => -CableLine.SideOf(Index);
        public float Heading => Rotation.Y + 0.95f;
        public float MoveSpeed => MathF.Abs(State.Speed);
        /// <summary>The HUD's keys for whoever rides this cabin (Core/PlayerActions.cs); getting out is the interact key's
        /// own prompt (AlightPoint).</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Feature.Driving) { foreach (var a in Feature.DriveActions(w)) yield return a; yield break; }
            if (State.Dock >= 0) { yield return PlayerAction.Note(Feature.StationShown(State.Dock)); yield break; }
            yield return PlayerAction.Note(State.Up ? Loc.F("Up to {0}", Feature.Line.Peak.Name) : Loc.T("Down to the valley"));
            if (SharedWorld.MaySkipTime && !Feature.Driven) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Skip to the station"), ActionSlot.Context, 0);
        }

        /// <summary>Hangs the cabin where the line says it is now.</summary>
        public void Place(CableLine line, CabinState st, float dt)
        {
            State = st;
            int side = CableLine.SideOf(Index);
            var p = line.At(st.Along, side);
            float y = line.RopeY(st.Along);
            GlobalPosition = new Vector3(p.X, y, p.Z);
            Rotation = new Vector3(0, Mathf.Atan2(-line.Dir.X, -line.Dir.Z), 0);
            Carriage.Rotation = new Vector3(MathF.Atan(line.RopeSlope(st.Along)), 0, 0);
            // a pendulum Hang long: it hangs back while the cabin speeds up, swings on when it slows down
            float want = -MathF.Atan(st.Accel / 9.8f);
            const float w2 = 9.8f / CableLine.Hang;
            dt = Math.Min(dt, 0.05f);
            swingV += (-(swing - want) * w2 - swingV * 0.55f) * dt;
            swing += swingV * dt;
            float sway = st.Dock >= 0 ? 0f : 0.006f * MathF.Sin((float)Time.GetTicksMsec() * 0.0011f + Index * 2f);
            Swing.Rotation = new Vector3(swing, 0, sway);
        }

        /// <summary>A bench place's hips in the world (0..2), facing the door.</summary>
        public Transform3D Seat(int place)
        {
            var local = new Vector3(-Door * CableCarMeshes.HipX, CableCarMeshes.BenchY - CableLine.Hang, CableCarMeshes.BenchZ[Math.Clamp(place, 0, 2)]);
            var xf = Swing.GlobalTransform;
            return new Transform3D(new Basis(Vector3.Up, Rotation.Y - Door * Mathf.Pi * 0.5f), xf * local);
        }

        /// <summary>Just outside the door, at the floor's height (where one gets in).</summary>
        public Vector3 DoorPoint => Swing.GlobalTransform * new Vector3(Door * (CableCarMeshes.CabW * 0.5f + 0.3f), 1f - CableLine.Hang, 0);
    }

    [GameFeature("cablecar", 125)]
    public sealed partial class CableCarFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>A cable car rider is sent as on the train, with this plus the cabin for the car.</summary>
        public const byte NetCar = 250;

        GameWorld world;
        Heightfield hf;
        public CableLine Line { get; private set; }
        StaticShapes shapes;
        readonly CableCabin[] cabins = new CableCabin[2];
        readonly List<OmniLight3D> lamps = new();
        readonly int[] lastDock = { -2, -2 };
        double frozenT;
        int place;
        public CableCabin RidingCabin => world?.Player.Riding as CableCabin;
        public bool Riding => RidingCabin != null;
        /// <summary>The bench place the player sits on.</summary>
        public int Place => driving ? (driverUp ? DriverUp : DriverDown) : place;
        /// <summary>The clock the cabins run on (seconds; the shared clock, going on while it is frozen).</summary>
        public double Clock => (world.Time.Day * 24.0 + world.Time.Hour) * 60.0 * world.Time.MinutesPerHour + frozenT;

        public void Init(GameWorld w)
        {
            world = w;
            hf = w.HF;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Line = CableLine.Get(hf);
            if (Line == null) { GD.Print($"[cablecar] no cable car in this world ({CableLine.Report})"); return; }
            shapes = new StaticShapes(GetWorld3D());
            Station(0);
            Station(1);
            Towers();
            Ropes();
            for (int k = 0; k < 2; k++)
            {
                var c = new CableCabin { Name = "Cabin" + k, Feature = this, Index = k };
                c.Swing = new Node3D { Name = "Swing" };
                c.AddChild(c.Swing);
                var b = new MeshBuilder();
                CableCarMeshes.Cabin(b, c.Door);
                var body = b.ToInstance("Body");
                body.Position = new Vector3(0, -CableLine.Hang, 0);
                c.Swing.AddChild(body);
                b = new MeshBuilder();
                CableCarMeshes.Carriage(b);
                c.Carriage = b.ToInstance("Carriage");
                c.AddChild(c.Carriage);
                AddChild(c);
                cabins[k] = c;
                c.Place(Line, CabinNow(k), 0f);
            }
            for (int st = 0; st < 2; st++)
            {
                w.Interactables.Add(new BoardPoint(this, st));
                w.Interactables.Add(new BellPoint(this, st));
            }
            w.Interactables.Add(new AlightPoint(this));
            // (only when one plays alone: the clock is everyone's; refused, the one who asked is told)
            SharedWorld.On("cablecar_call", (who, st) => { if (int.TryParse(st, out int s) && !Call(s)) SharedWorld.Tell(who, "toast", NoSkipWhy); });
            SharedWorld.On("cablecar_skip", (who, k) => { if (int.TryParse(k, out int c) && !Skip(c)) SharedWorld.Tell(who, "toast", NoSkipWhy); });
            InitDrive(w);
            GD.Print($"[cablecar] up {Line.Peak.Name} from ({Line.Bottom.X:0}, {Line.Bottom.Z:0}): {Line.Length:0} m, {Line.Towers.Count} towers, " +
                $"a trip of {Line.Travel:0} s, in {sw.ElapsedMilliseconds} ms ({CableLine.Report})");
        }

        public override void _ExitTree() { shapes?.Free(); Seats.RemoveOf(this); }

        // ------------------------------------------------------------------ building it

        /// <summary>A station's frame: its platform's middle, its mouth (-Z) toward the other station.</summary>
        public Transform3D StationXf(int st)
        {
            var c = st == 0 ? Line.Bottom : Line.Top;
            var d = st == 0 ? Line.Dir : Line.Dir * -1f;
            return new Transform3D(Basis.LookingAt(new Vector3(d.X, 0, d.Z), Vector3.Up), new Vector3(c.X, st == 0 ? Line.BottomFloor : Line.TopFloor, c.Z));
        }

        /// <summary>Is p in a station's hall (grown by margin) or in a cabin? (The dogs stay out: Ambient/DogsFeature.)</summary>
        public bool Indoors(Vector3 p, float margin = 0f)
        {
            if (Line == null) return false;
            for (int st = 0; st < 2; st++)
            {
                var c = st == 0 ? Line.Bottom : Line.Top;
                if (MathF.Abs(p.X - c.X) > 12f || MathF.Abs(p.Z - c.Z) > 12f) continue;
                var l = StationXf(st).AffineInverse() * p;
                if (MathF.Abs(l.X) < CableLine.HallHalfW + margin && MathF.Abs(l.Z) < CableLine.HallHalfL + margin && l.Y > -1.5f && l.Y < CableCarMeshes.Eaves) return true;
            }
            foreach (var c in cabins)
            {
                if (c == null || c.GlobalPosition.DistanceSquaredTo(p) > 64f) continue;
                var l = c.Swing.GlobalTransform.AffineInverse() * p;
                if (MathF.Abs(l.X) < CableCarMeshes.CabW * 0.5f + margin && MathF.Abs(l.Z) < CableCarMeshes.CabL * 0.5f + margin && l.Y > -CableLine.Hang - 1f && l.Y < 0f) return true;
            }
            return false;
        }

        public string StationName(int st) => st == 0 ? "The valley station" : $"The summit of {Line.Peak.Name}";
        /// <summary>A station's name as the player reads it (StationName stays English for MCP and the agents).</summary>
        public string StationShown(int st) => st == 0 ? Loc.T("The valley station") : Loc.F("The summit of {0}", Line.Peak.Name);

        void Station(int st)
        {
            var xf = StationXf(st);
            float floor = xf.Origin.Y;
            float Ground(float x, float z) { var p = xf * new Vector3(x, 0, z); return hf.Height(p.X, p.Z) - floor; }
            var b = new MeshBuilder();
            using (b.PushXf(xf)) CableCarMeshes.Station(b, st == 1, Ground, WorldLayout.Snow(xf.Origin.X, xf.Origin.Z) > 0.5f);
            // a bench on the platform, facing across it (World/Seats.cs)
            var bench = xf * new Transform3D(new Basis(Vector3.Up, -Mathf.Pi * 0.5f), new Vector3(-1.25f, 0, 0.6f));
            using (b.PushXf(bench)) PropMeshes.Build(b, "bench", -1, 17 + st);
            b.Use(Mat.Toon); b.UvScale = 1f;
            Seats.AddProp(this, "bench", -1, bench);
            var mi = b.ToInstance("Station" + st);
            mi.VisibilityRangeEnd = 900f;
            AddChild(mi);
            // the name over the door
            var town = WorldLayout.NearestTown(Line.Bottom);
            AddChild(new Label3D
            {
                Text = st == 0 ? Loc.F("Cable car to {0}", Line.Peak.Name) : town != null ? Loc.F("Cable car down to {0}", town.Name) : Loc.T("Cable car down to the valley"),
                Transform = xf * new Transform3D(Basis.Identity, new Vector3(0, 3.55f, CableLine.HallHalfL + 0.27f)),
                PixelSize = 0.005f, FontSize = 40, Width = 3.2f / 0.005f, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = Palette.Hex("#3b2a1c"), OutlineSize = 0, VisibilityRangeEnd = 80f,
            });
            // the lanterns by the door light up at night
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var l = new OmniLight3D
                {
                    Position = xf * new Vector3(sx * 1.9f, 2.45f, CableLine.HallHalfL + 0.5f), LightColor = Palette.Hex("#ffd9a0"), LightEnergy = 1.4f, OmniRange = 7f,
                    Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 25f,
                };
                AddChild(l);
                lamps.Add(l);
            }
            // what one walks on and bumps into: the platform, the walks along the walls, the bays a step down, the walls
            // to waist height, the back wall either side of the door, a rail all across the mouth
            float hw = CableLine.HallHalfW, hl = CableLine.HallHalfL;
            void Box(Vector3 c, Vector3 size) => shapes.Box(xf * new Transform3D(Basis.Identity, c), size);
            Box(new Vector3(0, -0.15f, 0), new Vector3(3.5f, 0.3f, 2 * hl));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box(new Vector3(sx * (hw - 0.4f), -0.15f, 0), new Vector3(0.8f, 0.3f, 2 * hl));
                Box(new Vector3(sx * CableLine.Gauge / 2, -0.62f, 0), new Vector3(2.6f, 0.2f, 2 * hl));
                Box(new Vector3(sx * (hw + 0.05f), 0.6f, 0), new Vector3(0.2f, 1.2f, 2 * hl));
                Box(new Vector3(sx * (hw + 1.4f) / 2, CableCarMeshes.Eaves / 2, hl + 0.05f), new Vector3(hw - 1.4f, CableCarMeshes.Eaves, 0.3f));
            }
            Box(new Vector3(0, 0.5f, -hl + 0.1f), new Vector3(2 * hw, 1f, 0.15f));
            Box(new Vector3(0, CableLine.Hang / 2, CableCarMeshes.WheelZ), new Vector3(0.45f, CableLine.Hang, 0.45f));
            if (st == 0)
            {
                // the plinth, and a ramp under the steps from the door down to the ground
                float lo = 0f;
                foreach (float sx in new[] { -1f, 0f, 1f })
                    foreach (float sz in new[] { -1f, 0f, 1f }) lo = MathF.Min(lo, Ground(sx * hw, sz * hl));
                float depth = -lo + 0.6f;
                Box(new Vector3(0, -0.3f - depth / 2, 0), new Vector3(2 * hw + 0.3f, depth, 2 * hl + 0.3f));
                int n = CableCarMeshes.Steps(Ground);
                if (n > 0) Ramp(xf, new Vector3(0, 0, hl), new Vector3(0, -n * CableCarMeshes.StepRise - 0.3f, hl + 0.25f + (n + 0.5f) * CableCarMeshes.StepRun));
            }
            else
            {
                float gd = MathF.Min(-0.05f, Ground(0, hl + CableCarMeshes.RampRun));
                Ramp(xf, new Vector3(0, 0, hl), new Vector3(0, gd, hl + CableCarMeshes.RampRun + 0.4f));
            }
        }

        /// <summary>A slab whose top runs from a to b (station local), 2.6 m wide.</summary>
        void Ramp(Transform3D xf, Vector3 a, Vector3 b)
        {
            var d = b - a;
            var z = d.Normalized();
            var x = Vector3.Right;
            var y = z.Cross(x).Normalized();
            if (y.Y < 0) y = -y;
            var c = (a + b) * 0.5f - y * 0.2f;
            shapes.Box(xf * new Transform3D(new Basis(x, y, z), c), new Vector3(2.6f, 0.4f, d.Length() + 0.3f));
        }

        void Towers()
        {
            foreach (var t in Line.Towers)
            {
                var basis = Basis.LookingAt(new Vector3(Line.Dir.X, 0, Line.Dir.Z), Vector3.Up);
                var xf = new Transform3D(basis, new Vector3(t.At.X, t.Ground, t.At.Z));
                float Ground(float x, float z) { var p = xf * new Vector3(x, 0, z); return hf.Height(p.X, p.Z) - t.Ground; }
                var b = new MeshBuilder();
                using (b.PushXf(xf)) CableCarMeshes.Tower(b, t.Height, Ground, WorldLayout.Snow(t.At.X, t.At.Z) > 0.5f);
                var mi = b.ToInstance("Tower" + t.Index);
                mi.VisibilityRangeEnd = 1400f;
                AddChild(mi);
                // the legs
                float fx = CableLine.TowerSpread(t.Height), fz = CableLine.TowerSpreadAlong(t.Height);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        var foot = xf * new Vector3(sx * fx, 0, sz * fz);
                        shapes.Cylinder(foot.X, hf.Height(foot.X, foot.Z) - 0.3f, foot.Z, 0.45f, 3.5f);
                    }
            }
        }

        /// <summary>The two track ropes, from round one bullwheel to round the other, sagging between the supports.</summary>
        void Ropes()
        {
            var b = new MeshBuilder();
            var ink = Palette.Hex("#2a2320");
            float back = CableCarMeshes.WheelZ;
            for (int side = -1; side <= 1; side += 2)
            {
                // (every few metres, and right at every support, where the rope bends over the saddle)
                var at = new List<float> { -back, Line.Length + back };
                for (float s = 0f; s < Line.Length; s += 3f) at.Add(s);
                foreach (var (s, _) in Line.Supports) at.Add(s);
                at.Sort();
                var path = new List<Vector3>();
                float last = float.MinValue;
                foreach (float s in at)
                {
                    if (s - last < 0.5f) continue;
                    last = s;
                    var p = Line.At(s, side);
                    path.Add(new Vector3(p.X, Line.RopeY(s), p.Z));
                }
                b.Tube(path, 0.05f, ink, 5, false);
            }
            var mi = b.ToInstance("Ropes", false);
            AddChild(mi);
        }

        // ------------------------------------------------------------------ the cabins

        public void Tick(double dt)
        {
            if (Line == null) return;
            if (world.Time.Frozen) frozenT += dt;
            DriveTick(dt);
            for (int k = 0; k < 2; k++)
            {
                var st = CabinNow(k);
                cabins[k].Place(Line, st, (float)dt);
                if (st.Dock != lastDock[k])
                {
                    if (lastDock[k] != -2 && RidingCabin == cabins[k]) (st.Dock >= 0 ? (Action<int>)Arrived : Departed)(st.Dock);
                    lastDock[k] = st.Dock;
                }
            }
            if (RidingCabin is CableCabin c)
            {
                if (driving) StandDriver();
                else SeatPlayer();
                if (!driving && world.Mode == GameMode.Play && c.State.Dock < 0)
                {
                    if (GameInput.JustPressed(GameInput.Skip))
                    {
                        if (!SharedWorld.MaySkipTime || Driven) world.Toast(Loc.T(NoSkipWhy));
                        else if (!SharedWorld.Ask("cablecar_skip", c.Index.ToString())) Skip(c.Index);
                    }
                    if (GameInput.JustPressed(GameInput.Interact) && world.Focus == null)
                        world.Toast(Loc.T(SharedWorld.MaySkipTime && !Driven ? "Hold on: the cable car is between stations. Press T to skip to the end of the ride." : "Hold on: the cable car is between stations."));
                }
            }
            bool night = world.Time.Night > 0.35f;
            if (lamps.Count > 0 && lamps[0].Visible != night) foreach (var l in lamps) l.Visible = night;
        }

        void Arrived(int st)
        {
            if (driving)
            {
                if (st == 1) Main.Instance?.Ui?.Hud?.ShowBanner(Line.Peak.Name);
                world.Toast(st == 1 ? Loc.F("The top of {0}. Passengers can get in and out; W takes it back down, E gets you out.", Line.Peak.Name)
                    : Loc.T("Down in the valley. Passengers can get in and out; W takes it up again, E gets you out."));
                return;
            }
            if (st == 1)
            {
                Main.Instance?.Ui?.Hud?.ShowBanner(Line.Peak.Name);
                world.Toast(Loc.F("The top of {0}, {1:0} m! Press E to get out, or stay in to go back down.", Line.Peak.Name, Line.Peak.Height));
            }
            else world.Toast(Loc.T("Back down in the valley. Press E to get out, or stay in to go up again."));
        }

        void Departed(int _)
        {
            var c = RidingCabin;
            if (c != null && !driving) world.Toast(c.State.Up ? Loc.F("Up we go, to {0}! T skips to the top.", Line.Peak.Name) : Loc.T("Down to the valley. T skips to the bottom."));
        }

        /// <summary>The cabin waiting at a station now, or null.</summary>
        public CableCabin DockedAt(int st)
        {
            foreach (var c in cabins) if (c != null && c.State.Dock == st) return c;
            return null;
        }

        public void Board(CableCabin c, int? at = null)
        {
            var p = world.Player;
            if (p.Riding != null || c == null) return;
            // (another player on the bench: the next place along)
            place = at ?? Math.Abs(SharedWorld.MyId) % 3;
            if (at == null && SeatTaken != null)
                for (int k = 0; k < 3; k++) if (!SeatTaken(c.Index, (place + k) % 3)) { place = (place + k) % 3; break; }
            p.Riding = c;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Rig.Pose = Characters.RigPose.Sit;
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
            world.SetMode(GameMode.Play);
            world.Cam.Target = c;
            world.Cam.TargetHeight = 1.3f - CableLine.Hang;
            world.Cam.Distance = 11f;
            world.Cam.Yaw = c.Heading;
            world.Cam.Pitch = 0.2f;
            world.Cam.Snap();
            SeatPlayer();
            var st = c.State;
            float wait = st.Dock >= 0 ? st.Left : 0f;
            if (st.Up) world.Toast(wait > 1f ? Loc.F("Next stop: the top of {0}, leaving in {1:0} s. T skips the ride.", Line.Peak.Name, wait)
                : Loc.F("Next stop: the top of {0}. T skips the ride.", Line.Peak.Name));
            else world.Toast(wait > 1f ? Loc.F("Down to the valley, leaving in {0:0} s. T skips the ride.", wait) : Loc.T("Down to the valley. T skips the ride."));
        }

        /// <summary>Multiplayer: is this bench place of this cabin taken by another player? (Set by the net feature.)</summary>
        public Func<int, int, bool> SeatTaken;

        public void Alight()
        {
            var p = world.Player;
            if (p.Riding is not CableCabin c) return;
            if (driving) LeaveControls();
            int st = c.State.Dock >= 0 ? c.State.Dock : (c.State.Along < Line.Length * 0.5f ? 0 : 1);
            p.Riding = null;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            // out onto the platform beside the door, facing the station's door
            var xf = StationXf(st);
            float side = MathF.Sign((xf.AffineInverse() * c.GlobalPosition).X);
            var spot = xf * new Vector3(side * 0.9f, 0.1f, -1.6f);
            var back = xf.Basis.Z;
            float face = Mathf.Atan2(-back.X, -back.Z);
            p.Teleport(spot, face);
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = 6.5f;
            world.Cam.Yaw = face;
            world.Cam.Snap();
            if (st == 1) world.Toast(Loc.F("Welcome to the top of {0}! The summit is out the door.", Line.Peak.Name));
        }

        void SeatPlayer()
        {
            var p = world.Player;
            if (p.Riding is not CableCabin c) return;
            var seat = c.Seat(place);
            p.GlobalPosition = seat.Origin + Vector3.Down * p.Rig.SitDrop;
            p.Rig.SitReach = CableCarMeshes.BenchReach;
            float yaw = seat.Basis.GetEuler().Y;
            p.Facing = yaw;
            p.Rig.Rotation = new Vector3(0, yaw, 0);
        }

        /// <summary>A bench place of a cabin in the world (for other players' copies), or null.</summary>
        public Transform3D? SeatTransform(int cabin, int at) => Line == null || cabin < 0 || cabin > 1 ? null
            : at >= DriverUp ? DriverStand(cabins[cabin], at == DriverUp) : cabins[cabin].Seat(at);

        /// <summary>The cabin on its way to this station gets there now (the clock moves on by about as long as one
        /// would have waited; the last few seconds of the ride are seen). False when time may not be skipped (others are
        /// playing).</summary>
        public bool Call(int st)
        {
            if (Line == null) return true;
            if (Driven) return DockedAt(st) != null;
            float due = Due(st);
            if (due <= 5f) return true;
            if (!SharedWorld.MaySkipTime) return false;
            AdvanceClock(due - 4f);
            return true;
        }

        /// <summary>A travelling cabin is at the end of its trip now. False when time may not be skipped.</summary>
        public bool Skip(int cabin)
        {
            if (Line == null) return true;
            var s = CabinNow(cabin);
            if (s.Dock >= 0) return true;
            if (!SharedWorld.MaySkipTime || Driven) return false;
            AdvanceClock(s.Left + 0.2f);
            return true;
        }

        void AdvanceClock(float seconds)
        {
            var t = world.Time;
            if (seconds <= 0) return;
            if (t.Frozen) { frozenT += seconds; return; }
            float h = t.Hour + seconds / (60f * t.MinutesPerHour);
            while (h >= 24f) { h -= 24f; t.Day++; }
            t.SetHour(h);
        }

        // ------------------------------------------------------------------ the things to press E on

        sealed class BoardPoint : IInteractable
        {
            readonly CableCarFeature f; readonly int st;
            public BoardPoint(CableCarFeature f, int st) { this.f = f; this.st = st; }
            public Vector3 InteractPoint => f.DockedAt(st)?.DoorPoint ?? new Vector3(0, -1000, 0);
            public float InteractRadius => 2.6f;
            public string InteractPrompt => st == 0 ? Loc.F("Ride the cable car up to {0}", f.Line.Peak.Name) : Loc.T("Ride the cable car down to the valley");
            public string InteractTitle => Loc.T("Cable car");
            public string InteractVerb => st == 0 ? Loc.F("Ride up to {0}", f.Line.Peak.Name) : Loc.T("Ride down to the valley");
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && f.DockedAt(st) != null;
            public void Interact(PlayerCharacter p) => f.Board(f.DockedAt(st));
        }

        sealed class BellPoint : IInteractable
        {
            readonly CableCarFeature f; readonly int st;
            public BellPoint(CableCarFeature f, int st) { this.f = f; this.st = st; }
            public Vector3 InteractPoint => f.StationXf(st) * (CableCarMeshes.Bell + new Vector3(0, 1.2f, 0));
            public float InteractRadius => 2.2f;
            float Due => f.Due(st);
            public string InteractPrompt => Loc.F("Ring for the cable car (due in {0:0} s)", Due);
            public string InteractTitle => Loc.T("Cable car");
            public string InteractVerb => Loc.F("Ring for it (due in {0:0} s)", Due);
            // (ringing skips time: only for a player alone in the game)
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !f.Driven && f.DockedAt(st) == null && Due > 8f && SharedWorld.MaySkipTime;
            public void Interact(PlayerCharacter p)
            {
                if (!SharedWorld.Ask("cablecar_call", st.ToString())) f.Call(st);
                f.world.Toast(Loc.T("Ding ding! The cable car is on its way."));
            }
        }

        sealed class AlightPoint : IInteractable
        {
            readonly CableCarFeature f;
            public AlightPoint(CableCarFeature f) { this.f = f; }
            public Vector3 InteractPoint => f.RidingCabin?.GlobalPosition ?? new Vector3(0, -1000, 0);
            public float InteractRadius => 60f;
            public bool WhileRiding => true;
            public string InteractPrompt => (f.Driving ? Loc.T("Leave the controls and get out") : f.RidingCabin?.State.Dock == 1 ? Loc.F("Get out at the top of {0}", f.Line.Peak.Name) : Loc.T("Get out in the valley"));
            public bool CanInteract(PlayerCharacter p) => p.Riding is CableCabin c && c.State.Dock >= 0;
            public void Interact(PlayerCharacter p) => f.Alight();
        }

        // ------------------------------------------------------------------ new game / save / load

        public void NewGame()
        {
            if (Riding) Alight();
            ResetDrive();
        }

        public JsonNode Save()
        {
            if (Line == null) return null;
            var o = new JsonObject { ["shift"] = shift };
            if (Riding) { o["riding"] = RidingCabin.Index; o["place"] = place; o["driving"] = driving; o["up"] = driverUp; }
            if (Driven) { o["driven"] = true; o["along"] = along0; }
            return o;
        }

        public void Load(JsonNode data)
        {
            if (Line == null) return;
            if (Riding) Alight();
            ResetDrive();
            shift = (double?)data?["shift"] ?? 0.0;
            if ((bool?)data?["driven"] == true)
            {
                // (whoever drove is not here now: the cabins go on to a station by themselves, unless it was us)
                Driven = true;
                DriverId = NoDriver;
                along0 = Math.Clamp((float?)data["along"] ?? 0f, 0f, Line.Length);
            }
            if (data?["riding"] is JsonNode r && (int)r is >= 0 and <= 1)
            {
                if ((bool?)data["driving"] == true && Driven) world.AfterLoad(() => ControlsDeferred((int)r, (bool?)data["up"] ?? true));
                else world.AfterLoad(() => BoardDeferred((int)r, (int?)data["place"] ?? 0));
            }
        }

        void ControlsDeferred(int cabin, bool up) => Mount(cabins[cabin], true, up);

        void BoardDeferred(int cabin, int at) => Board(cabins[cabin], at);

        // ------------------------------------------------------------------ MCP

        public string StateKey => "cablecar";

        public JsonNode McpState() => Line == null ? null : new JsonObject
        {
            ["cabins"] = new JsonArray(Cabin(0), Cabin(1)),
            ["riding"] = RidingCabin?.Index,
            ["driving"] = driving,
            ["driven"] = Driven,
        };

        JsonObject Cabin(int k)
        {
            var c = cabins[k];
            return new JsonObject
            {
                ["state"] = c.State.Dock >= 0 ? $"waiting at {(c.State.Dock == 0 ? "the valley" : "the summit")} for {c.State.Left:0} s" : $"going {(c.State.Up ? "up" : "down")}, there in {c.State.Left:0} s",
                ["along"] = Math.Round(c.State.Along, 1), ["position"] = McpCtx.V3(c.GlobalPosition), ["floor"] = McpCtx.V3(c.Swing.GlobalTransform * new Vector3(0, -CableLine.Hang, 0)),
            };
        }

        JsonObject StationJson(int st)
        {
            var xf = StationXf(st);
            return new JsonObject
            {
                ["name"] = StationName(st), ["platform"] = McpCtx.V3(xf.Origin), ["door"] = McpCtx.V3(xf * new Vector3(0, 0, CableLine.HallHalfL + 2f)),
                ["bell"] = McpCtx.V3(xf * CableCarMeshes.Bell), ["due_seconds"] = Due(st) is float d && d >= 0 ? Math.Round(d, 1) : null,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("cablecar_info", "The cable car up the highest peak: its two stations (platform, door, bell, when a cabin is due), its towers, " +
                "the length and how long a trip takes, the two cabins (where, waiting or travelling) and whether the player rides.", S.Object(), (c, a) =>
            {
                if (Line == null) throw new McpToolException($"this world has no cable car ({CableLine.Report})");
                var towers = new JsonArray();
                foreach (var t in Line.Towers)
                    towers.Add(new JsonObject { ["along"] = Math.Round(t.Along), ["at"] = McpCtx.V3(new Vector3(t.At.X, t.Ground, t.At.Z)), ["height"] = Math.Round(t.Height, 1) });
                return McpToolResult.Json(new JsonObject
                {
                    ["peak"] = Line.Peak.Name, ["summit"] = McpCtx.V3(new Vector3(Line.Peak.At.X, Line.Peak.Height, Line.Peak.At.Z)),
                    ["length"] = Math.Round(Line.Length), ["trip_seconds"] = Math.Round(Line.Travel), ["wait_seconds"] = CableLine.Dwell,
                    ["stations"] = new JsonArray(StationJson(0), StationJson(1)), ["towers"] = towers,
                    ["cabins"] = new JsonArray(Cabin(0), Cabin(1)), ["riding"] = RidingCabin?.Index, ["place"] = Riding ? place : null,
                    ["driven"] = Driven, ["driving"] = driving,
                });
            });
            r.Add("cablecar_ride", "Takes the player onto a station's platform (from: valley or summit; default the nearer), rings for the cable car " +
                "if none waits there, and gets in.", S.Object(("from", S.Str("valley or summit."))), async (c, a) =>
            {
                if (Line == null) throw new McpToolException($"this world has no cable car ({CableLine.Report})");
                if (world.Player.Riding is Horses.Horse) world.Feature<Horses.HorsesFeature>()?.Dismount();
                if (world.Player.Riding is Boats.Boat) world.Feature<Boats.BoatsFeature>()?.GetOut(false);
                if (world.Player.Riding is Carriages.Carriage) world.Feature<Carriages.CarriagesFeature>()?.GetOut();
                if (world.Player.Riding is Trains.TrainCar) world.Feature<Trains.RailwayFeature>()?.Alight();
                if (Riding) Alight();
                var pp = world.Player.GlobalPosition;
                int st = a.Str("from") switch
                {
                    "valley" or "bottom" => 0,
                    "summit" or "top" => 1,
                    null => (new P2(pp.X, pp.Z) - Line.Bottom).Length <= (new P2(pp.X, pp.Z) - Line.Top).Length ? 0 : 1,
                    var o => throw new McpToolException($"from must be valley or summit, not '{o}'"),
                };
                if (Driven && DockedAt(st) == null) throw new McpToolException("someone is driving the cable car: it comes when they bring it");
                if (!SharedWorld.MaySkipTime && DockedAt(st) == null && Due(st) > 18f)
                    throw new McpToolException($"others are playing: time can only be skipped alone, and the next cabin is due in {Due(st):0} s");
                world.Player.Teleport(StationXf(st) * new Vector3(0, 0.3f, -1.5f));
                if (DockedAt(st) == null && SharedWorld.MaySkipTime && !SharedWorld.Ask("cablecar_call", st.ToString())) Call(st);
                await c.WaitUntil(() => DockedAt(st) != null, 20, "the cable car");
                Board(DockedAt(st));
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["riding"] = RidingCabin?.Index, ["from"] = StationName(st), ["leaves_in"] = Math.Round(RidingCabin?.State.Left ?? 0, 1) });
            }, mutates: true, timeout: 30);
            r.Add("cablecar_skip", "Skips the rest of the ride: the cabin the player rides is at the end of its trip (as T while riding).", S.Object(), async (c, a) =>
            {
                if (RidingCabin is not CableCabin cab) throw new McpToolException("not in the cable car");
                if (Driven) throw new McpToolException(NoSkipWhy);
                if (!SharedWorld.MaySkipTime) throw new McpToolException($"others are playing: time can only be skipped alone ({cab.State.Left:0} s to go)");
                if (cab.State.Dock >= 0)
                {
                    // (still waiting to leave: let it go, then skip)
                    AdvanceClock(cab.State.Left + 1f);
                    await c.Frames(2);
                }
                if (SharedWorld.Ask("cablecar_skip", cab.Index.ToString())) await c.WaitUntil(() => cab.State.Dock >= 0, 5, "the cable car");
                else Skip(cab.Index);
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["at"] = cab.State.Dock >= 0 ? StationName(cab.State.Dock) : null, ["position"] = McpCtx.V3(world.Player.GlobalPosition) });
            }, mutates: true);
            RegisterDriveMcp(r);
            r.Add("cablecar_alight", "Gets out of the cable car (only while it waits at a station).", S.Object(), async (c, a) =>
            {
                if (RidingCabin is not CableCabin cab) throw new McpToolException("not in the cable car");
                if (cab.State.Dock < 0) throw new McpToolException($"the cable car is between stations ({cab.State.Left:0} s to go); cablecar_skip first");
                Alight();
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(world.Player.GlobalPosition) });
            }, mutates: true);
        }
    }
}
